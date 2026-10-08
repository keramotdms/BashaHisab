using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class ListingImageService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser,
    IImageValidationService validation, LocalListingImageStorage storage) : IListingImageService
{
    private IQueryable<RentalListing> Owned(string actorId) => database.Set<RentalListing>().AsNoTracking()
        .Where(l => database.Set<Unit>().Any(u => u.Id == l.UnitId && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actorId)));
    private IQueryable<ListingImage> Rows(long listingId) => database.Set<ListingImage>().AsNoTracking().Where(i => i.ListingId == listingId).OrderBy(i => i.DisplayOrder);
    private IQueryable<RentalListing> LockedOwned(long listingId, string actorId) => database.Set<RentalListing>()
        .FromSqlInterpolated($"SELECT * FROM dbo.rental_listings WITH (UPDLOCK, HOLDLOCK) WHERE Id = {listingId}").AsNoTracking()
        .Where(l => database.Set<Unit>().Any(u => u.Id == l.UnitId && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actorId)));

    public async Task<ImageOperationResult<OwnerAlbumPage>> ListAlbumsAsync(DraftPageRequest query, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<OwnerAlbumPage>(access);
        var check = DraftRules.Page(query);
        if (!check.IsValid) return Failed<OwnerAlbumPage>(check);
        var listings = Owned(actor!.UserId);
        var total = await listings.LongCountAsync(cancellationToken);
        var items = await listings.OrderBy(l => l.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(l => new OwnerAlbumLink(l.Id, l.Title)).ToListAsync(cancellationToken);
        return Success(new OwnerAlbumPage(items, total, query));
    }

    public async Task<ImageOperationResult<OwnerImageAlbum>> GetAlbumAsync(long listingId, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<OwnerImageAlbum>(access);
        var title = await Owned(actor!.UserId).Where(l => l.Id == listingId).Select(l => l.Title).SingleOrDefaultAsync(cancellationToken);
        if (title is null) return Missing<OwnerImageAlbum>();
        var images = await Rows(listingId).Select(i => new PublicListingImage(i.Id, i.Caption, i.DisplayOrder)).ToListAsync(cancellationToken);
        return Success(new OwnerImageAlbum(listingId, title, images));
    }

    public async Task<ImageOperationResult<long>> UploadAsync(long listingId, Stream content, string? caption, long? replaceImageId = null, CancellationToken cancellationToken = default)
    {
        // Authorize before consuming/decoding untrusted bytes. File names/MIME/claimed size are never trusted.
        var album = await GetAlbumAsync(listingId, cancellationToken);
        if (!album.Succeeded) return new(album.Outcome, default, album.Validation);
        var image = await LocalListingImageStorage.DecodeAsync(content, cancellationToken);
        if (image is null) return Failed<long>(new([new("File", "image", "Upload a valid JPEG or PNG of 1–4,194,304 bytes.", ValidationIssueKind.Input)]));
        return await Mutate(listingId, image, caption, replaceImageId, null, null, cancellationToken);
    }
    public Task<ImageOperationResult<long>> RemoveAsync(long listingId, long imageId, CancellationToken cancellationToken = default) =>
        Mutate(listingId, null, null, null, imageId, null, cancellationToken);
    public Task<ImageOperationResult<long>> ReorderAsync(long listingId, IReadOnlyList<long> imageIds, CancellationToken cancellationToken = default) =>
        Mutate(listingId, null, null, null, null, imageIds, cancellationToken);

    private async Task<ImageOperationResult<long>> Mutate(long listingId, ValidatedImage? upload, string? caption, long? replacementId,
        long? removalId, IReadOnlyList<long>? order, CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<long>(access);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == actor!.UserId, cancellationToken);
        if (user is null) return Failed<long>(DraftRules.Access(null));
        var trackedUser = database.Users.Local.FirstOrDefault(u => u.Id == user.Id);
        if (trackedUser is not null) database.Entry(trackedUser).State = EntityState.Detached;
        actor = await currentUser.GetActorAsync(cancellationToken);
        access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<long>(access);
        var listing = await LockedOwned(listingId, actor!.UserId).SingleOrDefaultAsync(cancellationToken);
        if (listing is null) return Missing<long>();
        var rows = await Rows(listingId).ToListAsync(cancellationToken);
        await storage.RecoverAsync(listingId, rows.Select(r => r.StorageKey).ToHashSet(StringComparer.Ordinal), cancellationToken);
        var targetId = replacementId ?? removalId;
        var target = targetId is null ? null : rows.SingleOrDefault(r => r.Id == targetId);
        if (targetId is not null && target is null) return Missing<long>();
        if (upload is not null)
        {
            var check = validation.ValidateMetadata(new(listingId, caption, upload.Bytes.LongLength),
                new(listingId, actor.UserId, rows.Count, upload.Format, replacementId is not null), actor);
            if (!check.IsValid) return Failed<long>(check);
        }
        if (order is not null)
        {
            var check = validation.ValidateOrder(new(listingId, order), new(listingId, actor.UserId, rows.Select(r => r.Id).ToArray()), actor);
            if (!check.IsValid) return Failed<long>(check);
        }
        ImageFileJournal? journal = null;
        var commitAttempted = false;
        try
        {
            if (upload is not null || target is not null)
                journal = await storage.PrepareAsync(listingId, upload, target is null ? [] : [target.StorageKey], cancellationToken);
            if (target is not null)
                await database.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.listing_images WHERE Id = {target.Id} AND ListingId = {listingId}", cancellationToken);
            rows.RemoveAll(r => r.Id == targetId);
            if (removalId is not null || order is not null)
            {
                if (order is not null) rows = order.Select(id => rows.Single(r => r.Id == id)).ToList();
                if (order is not null) await RebuildRows(listingId, rows, cancellationToken);
                else
                    for (var position = 0; position < rows.Count; position++)
                    {
                        var id = rows[position].Id;
                        var display = (byte)(position + 1);
                        await database.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.listing_images SET DisplayOrder = {display} WHERE Id = {id} AND ListingId = {listingId}", cancellationToken);
                    }
            }
            long resultId = listingId;
            if (upload is not null)
            {
                var row = new ListingImage
                {
                    ListingId = listingId,
                    StorageKey = journal!.NewKey!,
                    FileFormat = upload.Format == ImageFormat.Jpeg ? "JPEG" : "PNG",
                    FileSizeBytes = upload.Bytes.LongLength,
                    Caption = validation.NormalizeCaption(caption),
                    DisplayOrder = target?.DisplayOrder ?? checked((byte)(rows.Count + 1))
                    // CreatedAt comes from the approved SQL UTC default.
                };
                database.Add(row);
                await database.SaveChangesAsync(cancellationToken);
                resultId = row.Id;
            }
            commitAttempted = true;
            await transaction.CommitAsync(cancellationToken);
            await transaction.DisposeAsync();
            // Re-read authoritative committed references; reconciliation permanently purges
            // held old files and preserves the committed new file. Failure is not fake success.
            await ReconcileAsync(listingId, actor.UserId, cancellationToken);
            return Success(resultId);
        }
        catch
        {
            if (!commitAttempted)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                await transaction.DisposeAsync();
                await ReconcileAsync(listingId, actor.UserId, CancellationToken.None);
            }
            // Ambiguous commit or cleanup failure retains the journal. Next authorized
            // mutation reconciles against SQL under the same listing lock; no blind retry.
            throw;
        }
    }

    private async Task ReconcileAsync(long listingId, string ownerId, CancellationToken cancellationToken)
    {
        // Reacquire the serialization anchor after commit/rollback. Never reconcile
        // against an unlocked snapshot while another writer has a pending journal.
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await LockedOwned(listingId, ownerId).SingleOrDefaultAsync(cancellationToken) is null)
            throw new InvalidOperationException("Media reconciliation requires the original listing ownership.");
        var keys = await Rows(listingId).Select(r => r.StorageKey).ToListAsync(cancellationToken);
        await storage.RecoverAsync(listingId, keys.ToHashSet(StringComparer.Ordinal), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task RebuildRows(long listingId, IReadOnlyList<ListingImage> rows, CancellationToken cancellationToken)
    {
        // Immediate SQL uniqueness prohibits temporary invalid slots or direct swaps.
        // No image files are touched; IDs, creation times, captions and storage keys survive.
        await database.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.listing_images WHERE ListingId = {listingId}", cancellationToken);
        await database.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.listing_images ON", cancellationToken);
        try
        {
            for (var position = 0; position < rows.Count; position++)
            {
                var r = rows[position];
                var display = (byte)(position + 1);
                await database.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO dbo.listing_images (Id, ListingId, StorageKey, FileFormat, FileSizeBytes, DisplayOrder, Caption, CreatedAt) VALUES ({r.Id}, {listingId}, {r.StorageKey}, {r.FileFormat}, {r.FileSizeBytes}, {display}, {r.Caption}, {r.CreatedAt})", cancellationToken);
            }
        }
        finally { await database.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.listing_images OFF", CancellationToken.None); }
    }

    public async Task<PublicImageFile?> OpenPublicAsync(long imageId, CancellationToken cancellationToken = default)
    {
        var row = await database.Set<ListingImage>().AsNoTracking().Where(i => i.Id == imageId)
            .Select(i => new { i.StorageKey, i.FileFormat }).SingleOrDefaultAsync(cancellationToken);
        if (row is null) return null;
        var type = row.FileFormat switch { "JPEG" => "image/jpeg", "PNG" => "image/png", _ => null };
        if (type is null) return null;
        var content = storage.Open(row.StorageKey);
        return content is null ? null : new(content, type);
    }

    private static ImageOperationResult<T> Success<T>(T data) => new(ImageOperationOutcome.Success, data, new([]));
    private static ImageOperationResult<T> Missing<T>() => new(ImageOperationOutcome.NotFound, default, new([]));
    private static ImageOperationResult<T> Failed<T>(ValidationResult check) => new(
        check.Issues.Any(i => i.Kind == ValidationIssueKind.Forbidden) ? ImageOperationOutcome.Forbidden
        : check.Issues.Any(i => i.Kind == ValidationIssueKind.BusinessRule) ? ImageOperationOutcome.Conflict
        : ImageOperationOutcome.Invalid, default, check);
}
