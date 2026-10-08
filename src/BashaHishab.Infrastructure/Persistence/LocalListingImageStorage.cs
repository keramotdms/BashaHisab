using System.Text.Json;
using System.Text.RegularExpressions;
using BashaHishab.Domain.Marketplace;
using Microsoft.Extensions.Configuration;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Memory;

namespace BashaHishab.Infrastructure.Persistence;

public sealed record ValidatedImage(byte[] Bytes, ImageFormat Format);
public sealed record ImageFileJournal(string Id, long ListingId, string? NewKey, string[] RemovedKeys);

public sealed class LocalListingImageStorage(IConfiguration configuration)
{
    public const int MaximumBytes = 4194304;
    private static readonly SixLabors.ImageSharp.Configuration DecoderConfiguration = CreateDecoderConfiguration();
    private static SixLabors.ImageSharp.Configuration CreateDecoderConfiguration()
    {
        var result = SixLabors.ImageSharp.Configuration.Default.Clone();
        result.MemoryAllocator = MemoryAllocator.Create(new MemoryAllocatorOptions { AllocationLimitMegabytes = 256 });
        return result;
    }
    private string Root
    {
        get
        {
            var input = configuration["Media:StoragePath"];
            if (string.IsNullOrWhiteSpace(input) || !Path.IsPathFullyQualified(input))
                throw new InvalidOperationException("Configure an absolute Media__StoragePath outside wwwroot before media operations.");
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(input));
            if (root == Path.GetPathRoot(root) || root.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(x => x.Equals("wwwroot", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Media storage must be a dedicated directory outside wwwroot.");
            for (var folder = new DirectoryInfo(root); folder is not null; folder = folder.Parent)
                if (folder.Exists && (folder.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Media storage cannot use symbolic/reparse directories.");
            return root;
        }
    }

    public static async Task<ValidatedImage?> DecodeAsync(Stream input, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        while (true)
        {
            var count = await input.ReadAsync(chunk, cancellationToken);
            if (count == 0) break;
            if (buffer.Length + count > MaximumBytes) return null;
            await buffer.WriteAsync(chunk.AsMemory(0, count), cancellationToken);
        }
        if (buffer.Length == 0) return null;
        var bytes = buffer.ToArray();
        try
        {
            var detected = Image.DetectFormat(bytes);
            var format = detected.Name switch { "JPEG" => ImageFormat.Jpeg, "PNG" => ImageFormat.Png, _ => (ImageFormat?)null };
            if (format is null) return null;
            using var image = Image.Load(new DecoderOptions { Configuration = DecoderConfiguration }, bytes);
            return new(bytes, format.Value);
        }
        catch (UnknownImageFormatException) { return null; }
        catch (InvalidImageContentException) { return null; }
        catch (InvalidMemoryOperationException) { return null; }
    }

    public static bool ValidKey(string key) => Regex.IsMatch(key, "\\A[a-f0-9]{32}\\.(jpg|png)\\z", RegexOptions.CultureInvariant);
    private string FilePath(string key)
    {
        if (!ValidKey(key)) throw new InvalidOperationException("Invalid generated media key.");
        var path = Path.Combine(Root, key);
        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidOperationException("Media files cannot be symbolic links.");
        return path;
    }
    private string PendingRoot(long listingId)
    {
        if (listingId <= 0) throw new InvalidOperationException("Invalid media listing reference.");
        var parent = Path.Combine(Root, "pending");
        if (Directory.Exists(parent) && (File.GetAttributes(parent) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unsafe pending media directory.");
        var listing = Path.Combine(parent, listingId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (Directory.Exists(listing) && (File.GetAttributes(listing) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unsafe pending media directory.");
        return listing;
    }
    private string PendingPath(long listingId, string id)
    {
        if (!Guid.TryParseExact(id, "N", out _)) throw new InvalidOperationException("Invalid media operation reference.");
        return Path.Combine(PendingRoot(listingId), id);
    }

    public async Task<ImageFileJournal> PrepareAsync(long listingId, ValidatedImage? image, string[] removedKeys, CancellationToken cancellationToken)
    {
        var operation = Guid.NewGuid().ToString("N");
        var key = image is null ? null : Guid.NewGuid().ToString("N") + (image.Format == ImageFormat.Jpeg ? ".jpg" : ".png");
        foreach (var old in removedKeys) _ = FilePath(old);
        var directory = PendingPath(listingId, operation);
        Directory.CreateDirectory(directory);
        var journal = new ImageFileJournal(operation, listingId, key, removedKeys);
        // Write the durable intent before any public file changes. Malformed/partial journals
        // are reported, never discarded as a successful cleanup.
        await File.WriteAllTextAsync(Path.Combine(directory, "journal.json"), JsonSerializer.Serialize(journal), cancellationToken);
        if (image is not null) await File.WriteAllBytesAsync(Path.Combine(directory, "new"), image.Bytes, cancellationToken);
        if (key is not null) File.Move(Path.Combine(directory, "new"), FilePath(key));
        foreach (var old in removedKeys)
        {
            var source = FilePath(old);
            if (File.Exists(source)) File.Move(source, Path.Combine(directory, old));
        }
        return journal;
    }

    // Called under the listing write lock with authoritative current DB references.
    // If SQL is unavailable or commit was ambiguous, leave this intent for reconciliation.
    public async Task RecoverAsync(long listingId, IReadOnlySet<string> referencedKeys, CancellationToken cancellationToken)
    {
        var pending = PendingRoot(listingId);
        if (!Directory.Exists(pending)) return;
        if ((File.GetAttributes(pending) & FileAttributes.ReparsePoint) != 0) throw new IOException("Unsafe pending media directory.");
        foreach (var directory in Directory.EnumerateDirectories(pending))
        {
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new IOException("Unsafe pending media directory.");
            var record = Path.Combine(directory, "journal.json");
            var journal = JsonSerializer.Deserialize<ImageFileJournal>(await File.ReadAllTextAsync(record, cancellationToken))
                ?? throw new IOException("Invalid pending media journal.");
            if (journal.ListingId != listingId || Path.GetFullPath(directory) != PendingPath(listingId, journal.Id)) throw new IOException("Invalid media journal directory.");
            foreach (var key in journal.RemovedKeys)
            {
                var original = FilePath(key);
                var held = Path.Combine(directory, key);
                if (File.Exists(held) && (File.GetAttributes(held) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unsafe pending media file.");
                if (referencedKeys.Contains(key))
                {
                    if (File.Exists(held)) File.Move(held, original, true);
                }
                else if (File.Exists(held)) File.Delete(held);
            }
            if (journal.NewKey is { } newKey && !referencedKeys.Contains(newKey)) File.Delete(FilePath(newKey));
            var staged = Path.Combine(directory, "new");
            if (File.Exists(staged)) File.Delete(staged);
            File.Delete(record);
            Directory.Delete(directory); // Deliberately nonrecursive; unexpected files stop cleanup.
        }
        Directory.Delete(pending); // Listing-local journals avoid races with unrelated listings.
    }

    public Stream? Open(string key)
    {
        try { return new FileStream(FilePath(key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
}
