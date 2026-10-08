using System.Net;
using System.Reflection;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Infrastructure.Persistence;
using BashaHishab.Web.Controllers;
using BashaHishab.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace BashaHishab.IntegrationTests;

public sealed class ListingImageIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static byte[] ImageBytes(string format)
    {
        using var image = new Image<Rgba32>(1, 1);
        using var stream = new MemoryStream();
        if (format == "PNG") image.SaveAsPng(stream);
        else if (format == "JPEG") image.SaveAsJpeg(stream);
        else image.SaveAsGif(stream);
        return stream.ToArray();
    }

    [Theory]
    [InlineData("PNG")]
    [InlineData("JPEG")]
    public async Task DecoderValidatesRealPixelsAndPreservesOriginalBytes(string format)
    {
        var bytes = ImageBytes(format);
        var decoded = await LocalListingImageStorage.DecodeAsync(new MemoryStream(bytes));
        Assert.NotNull(decoded);
        Assert.Equal(bytes, decoded.Bytes);
        Assert.Equal(format, decoded.Format.ToString().ToUpperInvariant());
        Assert.True(bytes.Length < 2 * 1024 * 1024);
    }

    [Fact]
    public async Task DecoderRejectsUnsupportedCorruptEmptyAndOversizedContent()
    {
        foreach (var bytes in new[] { ImageBytes("GIF"), ImageBytes("PNG")[..12], Array.Empty<byte>(), new byte[4194305] })
            Assert.Null(await LocalListingImageStorage.DecodeAsync(new MemoryStream(bytes)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RealFileJournalReconcilesReplacementAgainstCommittedReferences(bool committed)
    {
        var root = Path.Combine(Path.GetTempPath(), "BashaHishab-image-test-" + Guid.NewGuid().ToString("N"));
        var storage = new LocalListingImageStorage(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Media:StoragePath"] = root }).Build());
        try
        {
            var png = await LocalListingImageStorage.DecodeAsync(new MemoryStream(ImageBytes("PNG")));
            var otherListing = await storage.PrepareAsync(2, png, [], default);
            var otherJournalPath = Path.Combine(root, "pending", "2", otherListing.Id, "journal.json");
            var otherIntent = await File.ReadAllTextAsync(otherJournalPath);
            await File.WriteAllTextAsync(otherJournalPath, "unfinished journal");
            var original = await storage.PrepareAsync(1, png, [], default);
            await storage.RecoverAsync(1, new HashSet<string> { original.NewKey! }, default);
            // Listing-local recovery cannot read another writer's unfinished intent.
            await File.WriteAllTextAsync(otherJournalPath, otherIntent);
            await storage.RecoverAsync(2, new HashSet<string>(), default);
            var replacement = await storage.PrepareAsync(1, png, [original.NewKey!], default);
            Assert.Null(storage.Open(original.NewKey!));
            var active = committed ? replacement.NewKey! : original.NewKey!;
            var deleted = committed ? original.NewKey! : replacement.NewKey!;
            await storage.RecoverAsync(1, new HashSet<string> { active }, default);
            using (var content = storage.Open(active))
            {
                Assert.NotNull(content);
                using var copy = new MemoryStream();
                await content.CopyToAsync(copy);
                Assert.Equal(png!.Bytes, copy.ToArray());
            }
            Assert.Null(storage.Open(deleted));
            Assert.Empty(Directory.EnumerateDirectories(Path.Combine(root, "pending")));
            await storage.PrepareAsync(1, null, [active], default);
            await storage.RecoverAsync(1, new HashSet<string>(), default);
            Assert.Null(storage.Open(active));
            Assert.Empty(Directory.EnumerateFiles(root));
        }
        finally
        {
            // Only the generated test directory is eligible; unexpected content fails cleanup.
            Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), Path.GetFullPath(root));
            if (Directory.Exists(Path.Combine(root, "pending"))) Directory.Delete(Path.Combine(root, "pending"));
            if (Directory.Exists(root)) Directory.Delete(root);
        }
    }

    [Theory]
    [InlineData("../photo.png")]
    [InlineData("C:\\photo.png")]
    [InlineData("https://example.com/photo.jpg")]
    [InlineData("photo.svg")]
    public void UntrustedStorageReferencesAreRejected(string key) => Assert.False(LocalListingImageStorage.ValidKey(key));

    [Theory]
    [InlineData("owner/listing-images")]
    [InlineData("owner/listings/1/images")]
    public async Task AnonymousOwnerPagesRequireLoginWithoutDatabase(string route)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync("/" + route);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task InvalidPublicImageIdIsAnonymousNotFoundWithoutDatabase()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/listing-images/0")).StatusCode);
    }

    [Theory]
    [InlineData("upload")]
    [InlineData("1/replace")]
    [InlineData("1/remove")]
    [InlineData("reorder")]
    public async Task WritesChallengeAnonymousAndCannotBePerformedByGet(string operation)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var route = "/owner/listings/1/images/" + operation;
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync(route)).StatusCode);
        var response = await client.PostAsync(route, new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public void RealOwnerQueryTranslatesOwnershipAndListingSerializationWithoutSqlConnection()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var service = Assert.IsType<ListingImageService>(scope.ServiceProvider.GetRequiredService<IListingImageService>());
        var query = Assert.IsAssignableFrom<IQueryable>(typeof(ListingImageService).GetMethod("LockedOwned", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(service, [1L, "owner-probe"]));
        var sql = query.ToQueryString();
        Assert.Contains("UPDLOCK, HOLDLOCK", sql);
        Assert.Contains("LandlordId", sql);
        Assert.Contains("@p0", sql);
        Assert.Equal(AccountPermissions.Landlord, typeof(OwnerListingImagesController).GetCustomAttribute<AuthorizeAttribute>()!.Policy);
        using var hostScope = factory.Services.CreateScope();
        Assert.Contains(hostScope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value.Filters,
            f => f is AutoValidateAntiforgeryTokenAttribute);
    }

    [Fact]
    public void PublicMetadataCannotExposeStoragePathsAndOwnerCommandsUsePolicyAndUploadLimits()
    {
        Assert.Equal(new[] { "Id", "Caption", "DisplayOrder" }, typeof(PublicListingImage).GetProperties().Select(p => p.Name));
        var owner = typeof(OwnerListingImagesController);
        Assert.NotNull(owner.GetCustomAttribute<AuthorizeAttribute>());
        foreach (var name in new[] { "Upload", "Replace" })
        {
            var method = owner.GetMethod(name)!;
            Assert.NotNull(method.GetCustomAttribute<HttpPostAttribute>());
            Assert.Equal(5242880L, method.CustomAttributes.Single(a => a.AttributeType == typeof(RequestSizeLimitAttribute)).ConstructorArguments[0].Value);
            Assert.Equal(5242880, method.GetCustomAttribute<RequestFormLimitsAttribute>()!.MultipartBodyLengthLimit);
        }
        Assert.NotNull(typeof(ListingImageContentController).GetCustomAttribute<AllowAnonymousAttribute>());
    }
}
