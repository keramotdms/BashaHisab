using BashaHishab.Application.Common;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Marketplace;

// Publication reviews persisted content, never browser-supplied content/occupancy/ownership.
public sealed record PublishListingRequest(string? ExpectedVersion);
public sealed record PublishedListing(long ListingId, DateTime PublishedAt);
public enum PublicationOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record PublicationResult(PublicationOutcome Outcome, PublishedListing? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == PublicationOutcome.Success;
}
public interface IListingPublicationService
{
    Task<PublicationResult> PublishAsync(long listingId, PublishListingRequest request, CancellationToken cancellationToken = default);
}

public static class ListingPublicationRules
{
    public static ValidationResult Review(ListingStatus status, string? expectedVersion, byte[] currentVersion)
    {
        var issues = new List<ValidationIssue>();
        if (status != ListingStatus.Draft)
            issues.Add(new("Status", "state", "Only a Draft can be published through this workflow.", ValidationIssueKind.BusinessRule));
        var version = DraftRules.DecodeVersion(expectedVersion);
        if (version is null)
            issues.Add(new("ExpectedVersion", "version", "A valid review version is required.", ValidationIssueKind.Input));
        else if (!version.SequenceEqual(currentVersion))
            issues.Add(new("ExpectedVersion", "stale", "This listing has changed. Review the current Draft before publishing.", ValidationIssueKind.BusinessRule));
        return new(issues);
    }

    public static ListingActivity Event(long listingId, string actorUserId, DateTime utc) => new()
    {
        ListingId = listingId,
        EventType = "Published",
        ActorUserId = actorUserId,
        OccurredAt = utc,
        PreviousStatus = "Draft",
        NewStatus = "Published"
    };
}
