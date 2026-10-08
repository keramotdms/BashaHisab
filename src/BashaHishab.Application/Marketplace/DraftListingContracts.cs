using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Marketplace;

public sealed record DraftPageRequest(int Page = 1, int PageSize = 25);
public sealed record DraftUnit(long UnitId, string PropertyName, string UnitLabel, string Address, string Area,
    string CityTown, string? PropertyType, int Bedrooms, int Bathrooms, int? Size, bool IsOccupied);
public sealed record DraftSummary(long Id, long UnitId, string Title, decimal AdvertisedRent, string PropertyName,
    string UnitLabel, string AvailabilityStatus, DateOnly? AvailableFrom, DateTime CreatedAt);
public sealed record DraftPage(IReadOnlyList<DraftSummary> Items, long Total, DraftPageRequest Query);
public sealed record DraftDetails(long Id, DraftUnit Unit, string Title, string Description, decimal AdvertisedRent,
    ListingAvailability Availability, DateOnly? AvailableFrom, IReadOnlyList<ListingAudienceType> Audiences,
    DateTime CreatedAt, string ExpectedVersion);
public sealed record DraftUpdateRequest(string? ExpectedVersion, string? Title, string? Description, decimal? AdvertisedRent,
    ListingAvailability Availability, DateOnly? AvailableFrom, IReadOnlyList<ListingAudienceType>? Audiences);
public sealed record DraftSaved(long ListingId);
public enum DraftOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record DraftResult<T>(DraftOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == DraftOutcome.Success;
}

public interface IDraftListingService
{
    Task<DraftResult<DraftUnit>> GetUnitAsync(long unitId, CancellationToken cancellationToken = default);
    Task<DraftResult<DraftPage>> ListAsync(DraftPageRequest query, CancellationToken cancellationToken = default);
    Task<DraftResult<DraftDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default);
    Task<DraftResult<DraftSaved>> CreateAsync(ListingRequest request, CancellationToken cancellationToken = default);
    Task<DraftResult<DraftSaved>> UpdateAsync(long listingId, DraftUpdateRequest request, CancellationToken cancellationToken = default);
}

// Command plans are validation results, not simulated persistence.
public sealed record DraftCreationPlan(ListingActivity Activity);
public static class DraftRules
{
    public static ValidationResult Access(BusinessActor? actor)
    {
        var rules = new Rules();
        rules.Require(AccountPermissions.Allows(actor, AccountPermissions.Landlord), "Actor", "permission",
            "An approved, enabled Landlord account is required.", ValidationIssueKind.Forbidden);
        return rules.Result();
    }

    public static ValidationResult Page(DraftPageRequest query)
    {
        var rules = new Rules();
        rules.Require(query.PageSize is >= 1 and <= 100, "PageSize", "range", "Page size must be between 1 and 100.");
        rules.Require(query.Page >= 1 && (long)(query.Page - 1) * query.PageSize <= int.MaxValue, "Page", "range", "Use a valid page number.");
        return rules.Result();
    }

    public static ValidationResult Create(ListingContext context)
    {
        var rules = new Rules();
        rules.Require(!context.HasActiveTenancy, "UnitId", "occupied", "Create a Draft only for a vacant unit.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    public static ValidationResult Update(ListingStatus status, string? expectedVersion, byte[] currentVersion)
    {
        var rules = new Rules();
        rules.Require(status == ListingStatus.Draft, "Status", "state", "Only a Draft can be edited through this workflow.", ValidationIssueKind.BusinessRule);
        var version = DecodeVersion(expectedVersion);
        rules.Require(version is not null, "ExpectedVersion", "version", "A valid review version is required.");
        if (version is not null) rules.Require(version.SequenceEqual(currentVersion), "ExpectedVersion", "stale",
            "This Draft has changed. Review the current version before saving.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    public static byte[]? DecodeVersion(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Length > 24) return null;
        try { var bytes = Convert.FromBase64String(input); return bytes.Length == 8 ? bytes : null; }
        catch (FormatException) { return null; }
    }

    public static DraftCreationPlan Creation(BusinessActor actor, DateTime utc) => new(new ListingActivity
    { EventType = "Created", ActorUserId = actor.UserId, OccurredAt = utc, PreviousStatus = null, NewStatus = "Draft" });

    public static string AvailabilityValue(ListingAvailability availability) => availability switch
    {
        ListingAvailability.Available => "Available",
        ListingAvailability.NotAvailable => "Not Available",
        _ => throw new ArgumentOutOfRangeException(nameof(availability))
    };
    public static ListingAvailability ReadAvailability(string value) => value switch
    {
        "Available" => ListingAvailability.Available,
        "Not Available" => ListingAvailability.NotAvailable,
        _ => throw new InvalidOperationException("Unknown stored availability.")
    };
    public static string AudienceValue(ListingAudienceType audience) => audience switch
    {
        ListingAudienceType.Bachelor => "Bachelor",
        ListingAudienceType.SubLet => "Sub-let",
        ListingAudienceType.SmallFamily => "Small Family",
        ListingAudienceType.LargeFamily => "Large Family",
        _ => throw new ArgumentOutOfRangeException(nameof(audience))
    };
    public static ListingAudienceType ReadAudience(string value) => value switch
    {
        "Bachelor" => ListingAudienceType.Bachelor,
        "Sub-let" => ListingAudienceType.SubLet,
        "Small Family" => ListingAudienceType.SmallFamily,
        "Large Family" => ListingAudienceType.LargeFamily,
        _ => throw new InvalidOperationException("Unknown stored audience.")
    };
}
