using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Marketplace;

public enum OwnerListingCommand { Pause, Close }
public sealed record ListingLifecycleRequest(string? ExpectedVersion);
public sealed record OwnerListingState
{
    public long Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string PropertyName { get; init; } = string.Empty;
    public string UnitLabel { get; init; } = string.Empty;
    public ListingStatus Status { get; init; }
}
public sealed record OwnerListingStatePage(IReadOnlyList<OwnerListingState> Items, long Total, DraftPageRequest Query);
public sealed record OwnerListingStateDetails(OwnerListingState Listing, string ExpectedVersion, string? HideReason = null);
public sealed record ListingTransition(long ListingId, ListingStatus PreviousStatus, ListingStatus NewStatus, DateTime OccurredAt);
public enum ListingLifecycleOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record ListingLifecycleResult<T>(ListingLifecycleOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == ListingLifecycleOutcome.Success;
}
public interface IListingLifecycleService
{
    Task<ListingLifecycleResult<OwnerListingStatePage>> ListAsync(DraftPageRequest query, CancellationToken cancellationToken = default);
    Task<ListingLifecycleResult<OwnerListingStateDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default);
    Task<ListingLifecycleResult<ListingTransition>> PauseAsync(long listingId, ListingLifecycleRequest request, CancellationToken cancellationToken = default);
    Task<ListingLifecycleResult<ListingTransition>> CloseAsync(long listingId, ListingLifecycleRequest request, CancellationToken cancellationToken = default);
}

public static class ListingLifecycleRules
{
    public static bool Allows(ListingStatus status, OwnerListingCommand command) => command switch
    {
        OwnerListingCommand.Pause => status == ListingStatus.Published,
        OwnerListingCommand.Close => status is ListingStatus.Published or ListingStatus.Paused,
        _ => false
    };

    public static ValidationResult Review(BusinessActor? actor, string ownerId, ListingStatus status,
        OwnerListingCommand command, string? expectedVersion, byte[] currentVersion)
    {
        var rules = new Rules();
        rules.Require(DraftRules.Access(actor).IsValid && actor?.UserId == ownerId, "Actor", "permission",
            "An approved, enabled owning Landlord is required.", ValidationIssueKind.Forbidden);
        rules.Require(Allows(status, command), "Status", "state", "This transition is not available for the current listing state.", ValidationIssueKind.BusinessRule);
        var version = DraftRules.DecodeVersion(expectedVersion);
        rules.Require(version is not null, "ExpectedVersion", "version", "A valid review version is required.");
        if (version is not null)
            rules.Require(version.SequenceEqual(currentVersion), "ExpectedVersion", "stale", "This listing has changed. Review its current state before trying again.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    // Only called after Review succeeds against authoritative storage inside the transaction.
    public static ListingActivity Event(long listingId, string actorId, ListingStatus previous, OwnerListingCommand command, DateTime utc)
    {
        if (!Allows(previous, command)) throw new InvalidOperationException("Invalid owner listing transition.");
        var next = command == OwnerListingCommand.Pause ? "Paused" : "Closed";
        return new() { ListingId = listingId, ActorUserId = actorId, OccurredAt = utc, EventType = next, PreviousStatus = previous.ToString(), NewStatus = next };
    }
}
