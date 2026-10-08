using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Marketplace;

public sealed record ListingRequest(long UnitId, string? Title, string? Description, decimal? AdvertisedRent,
    ListingAvailability Availability, DateOnly? AvailableFrom, IReadOnlyList<ListingAudienceType>? Audiences);
public sealed record ListingContext(long UnitId, string LandlordId, ListingStatus Status,
    bool HasActiveTenancy, bool HasOtherPublishedListing);
public sealed record PublicListingContext(ListingStatus Status, ListingAvailability Availability,
    DateOnly? AvailableFrom, bool HasActiveTenancy);
public sealed record ListingVisibility(bool IsVisible);

public interface IListingValidationService
{
    ValidationResult ValidateDetails(ListingRequest request, ListingContext context, BusinessActor actor);
    ValidationResult ValidatePublish(ListingRequest request, ListingContext context, BusinessActor actor);
    ListingVisibility GetPublicVisibility(PublicListingContext context, DateOnly businessDate);
}

public sealed record ImageMetadataRequest(long ListingId, string? Caption, long FileSizeBytes);
// Format must be provided by a real server-side decoder, not MIME or client input.
public sealed record ImageValidationContext(long ListingId, string LandlordId,
    int ActiveImageCount, ImageFormat? DecodedFormat, bool IsReplacement);
public sealed record ImageOrderRequest(long ListingId, IReadOnlyList<long>? ImageIds);
public sealed record ImageOrderContext(long ListingId, string LandlordId, IReadOnlyList<long> ActiveImageIds);

public interface IImageValidationService
{
    string? NormalizeCaption(string? caption);
    ValidationResult ValidateMetadata(ImageMetadataRequest request, ImageValidationContext context, BusinessActor actor);
    ValidationResult ValidateOrder(ImageOrderRequest request, ImageOrderContext context, BusinessActor actor);
}
