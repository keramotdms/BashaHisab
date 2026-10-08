using BashaHishab.Application.Common;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Marketplace;

public sealed record PublicListingQuery(string? Location = null, decimal? MinPrice = null, decimal? MaxPrice = null,
    int? Bedrooms = null, int? Bathrooms = null, string? PropertyType = null, ListingAudienceType? Audience = null,
    int Page = 1, int PageSize = 25);
public sealed record PublicListingCard
{
    public long Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Area { get; init; } = string.Empty;
    public string CityTown { get; init; } = string.Empty;
    public decimal AdvertisedRent { get; init; }
    public string? PropertyType { get; init; }
    public int Bedrooms { get; init; }
    public int Bathrooms { get; init; }
    public int? Size { get; init; }
    public DateOnly AvailableFrom { get; init; }
    public PublicListingImage? CoverImage { get; init; }
}
public sealed record PublicListingDetails(long Id, string Title, string Description, string Address, string Area,
    string CityTown, decimal AdvertisedRent, string? PropertyType, int Bedrooms, int Bathrooms, int? Size,
    string AvailabilityStatus, DateOnly AvailableFrom, string OwnerDisplayName, IReadOnlyList<ListingAudienceType> Audiences)
{
    public IReadOnlyList<PublicListingImage> Images { get; init; } = [];
}
public sealed record PublicListingPage(IReadOnlyList<PublicListingCard> Items, long Total, PublicListingQuery Query);
public enum PublicListingOutcome { Success, Invalid, NotFound }
public sealed record PublicListingResult<T>(PublicListingOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == PublicListingOutcome.Success;
}
public interface IPublicListingService
{
    Task<PublicListingResult<PublicListingPage>> BrowseAsync(PublicListingQuery query, CancellationToken cancellationToken = default);
    Task<PublicListingResult<PublicListingDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default);
}

public static class PublicListingRules
{
    public static PublicListingQuery Normalize(PublicListingQuery query) => query with
    {
        Location = string.IsNullOrWhiteSpace(query.Location) ? null : query.Location.Trim(),
        PropertyType = string.IsNullOrWhiteSpace(query.PropertyType) ? null : query.PropertyType.Trim()
    };

    public static ValidationResult Validate(PublicListingQuery query)
    {
        var rules = new Rules();
        rules.Text(query.Location, nameof(query.Location), 100, required: false);
        rules.Text(query.PropertyType, nameof(query.PropertyType), 100, required: false);
        if (query.MinPrice.HasValue) rules.Money(query.MinPrice, nameof(query.MinPrice), positive: false);
        if (query.MaxPrice.HasValue) rules.Money(query.MaxPrice, nameof(query.MaxPrice), positive: false);
        rules.Require(!query.MinPrice.HasValue || !query.MaxPrice.HasValue || query.MinPrice <= query.MaxPrice,
            "Price", "range", "Minimum price cannot exceed maximum price.");
        rules.Require(query.Bedrooms is null or >= 1, nameof(query.Bedrooms), "range", "Bedrooms must be a positive whole number.");
        rules.Require(query.Bathrooms is null or >= 1, nameof(query.Bathrooms), "range", "Bathrooms must be a positive whole number.");
        if (query.Audience.HasValue) rules.Known(query.Audience.Value, nameof(query.Audience));
        rules.Require(query.PageSize is >= 1 and <= 100, "PageSize", "range", "Page size must be between 1 and 100.");
        rules.Require(query.Page >= 1 && (long)(query.Page - 1) * query.PageSize <= int.MaxValue,
            "Page", "range", "Use a valid page number.");
        return rules.Result();
    }

    // Approved business timezone; independent of request input and the machine's local zone.
    public static DateOnly BusinessDate(DateTimeOffset utc) => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(utc, TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka")).DateTime);
}
