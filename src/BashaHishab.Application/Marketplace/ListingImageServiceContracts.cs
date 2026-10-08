using BashaHishab.Application.Common;

namespace BashaHishab.Application.Marketplace;

public sealed record PublicListingImage(long Id, string? Caption, byte DisplayOrder);
public sealed record OwnerImageAlbum(long ListingId, string Title, IReadOnlyList<PublicListingImage> Images);
public sealed record OwnerAlbumLink(long Id, string Title);
public sealed record OwnerAlbumPage(IReadOnlyList<OwnerAlbumLink> Items, long Total, DraftPageRequest Query);
public enum ImageOperationOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record ImageOperationResult<T>(ImageOperationOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == ImageOperationOutcome.Success;
}
// Server-owned stream; never includes a filesystem/storage key in an HTTP DTO.
public sealed record PublicImageFile(Stream Content, string ContentType);
public interface IListingImageService
{
    Task<ImageOperationResult<OwnerAlbumPage>> ListAlbumsAsync(DraftPageRequest query, CancellationToken cancellationToken = default);
    Task<ImageOperationResult<OwnerImageAlbum>> GetAlbumAsync(long listingId, CancellationToken cancellationToken = default);
    Task<ImageOperationResult<long>> UploadAsync(long listingId, Stream content, string? caption, long? replaceImageId = null, CancellationToken cancellationToken = default);
    Task<ImageOperationResult<long>> RemoveAsync(long listingId, long imageId, CancellationToken cancellationToken = default);
    Task<ImageOperationResult<long>> ReorderAsync(long listingId, IReadOnlyList<long> imageIds, CancellationToken cancellationToken = default);
    Task<PublicImageFile?> OpenPublicAsync(long imageId, CancellationToken cancellationToken = default);
}
