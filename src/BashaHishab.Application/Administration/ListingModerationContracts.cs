using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Administration;

public enum ListingModerationCommand { Hide, Restore }
public sealed record ListingModerationRequest(string? ExpectedVersion, string? Reason);
public sealed record AdminListingSummary
{
    public long Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string PropertyName { get; init; } = string.Empty;
    public string UnitLabel { get; init; } = string.Empty;
    public string OwnerDisplayName { get; init; } = string.Empty;
    public ListingStatus Status { get; init; }
    public decimal AdvertisedRent { get; init; }
    public string Availability { get; init; } = string.Empty;
    public DateOnly? AvailableFrom { get; init; }
}
public sealed record AdminListingDetails(AdminListingSummary Listing, string Description, string Address, string Area, string CityTown,
    string? PropertyType, int Bedrooms, int Bathrooms, int? Size, IReadOnlyList<string> Audiences,
    IReadOnlyList<PublicListingImage> Images, string ExpectedVersion);
public sealed record AdminListingPage(IReadOnlyList<AdminListingSummary> Items, long Total, DraftPageRequest Query);
public sealed record ListingModerationHistory(long Id, string Action, string Reason, string? PreviousStatus, string? NewStatus, string ModeratorUserId, DateTime OccurredAt);
public sealed record ListingModerationHistoryPage(long ListingId, IReadOnlyList<ListingModerationHistory> Items, long Total, DraftPageRequest Query);
public sealed record ListingModerated(long ListingId, ListingStatus NewStatus);
public enum ListingModerationOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record ListingModerationResult<T>(ListingModerationOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == ListingModerationOutcome.Success;
}
public interface IListingModerationService
{
    Task<ListingModerationResult<AdminListingPage>> ListAsync(DraftPageRequest query, CancellationToken cancellationToken = default);
    Task<ListingModerationResult<AdminListingDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default);
    Task<ListingModerationResult<ListingModerationHistoryPage>> HistoryAsync(long listingId, DraftPageRequest query, CancellationToken cancellationToken = default);
    Task<ListingModerationResult<ListingModerated>> HideAsync(long listingId, ListingModerationRequest request, CancellationToken cancellationToken = default);
    Task<ListingModerationResult<ListingModerated>> RestoreAsync(long listingId, ListingModerationRequest request, CancellationToken cancellationToken = default);
}

public static class ListingModerationRules
{
    public static ValidationResult Access(BusinessActor? actor)
    {
        var rules = new Rules();
        rules.Require(AccountPermissions.Allows(actor, AccountPermissions.ListingModeration) && !string.IsNullOrWhiteSpace(actor?.UserId), "Actor", "permission",
            "An approved, enabled Admin with listing moderation permission is required.", ValidationIssueKind.Forbidden);
        return rules.Result();
    }
    public static bool Allows(ListingStatus status, ListingModerationCommand command) => command switch
    {
        ListingModerationCommand.Hide => status is ListingStatus.Published or ListingStatus.Paused,
        ListingModerationCommand.Restore => status == ListingStatus.Hidden,
        _ => false
    };
    public static ValidationResult Review(BusinessActor? actor, ListingStatus status, ListingModerationCommand command,
        ListingModerationRequest request, byte[] currentVersion, ModerationEvent? latestEvent)
    {
        var issues = Access(actor).Issues.ToList();
        var rules = new Rules();
        rules.Text(request.Reason, "Reason", 500);
        rules.Require(Allows(status, command), "Status", "state", "This moderation transition is not available for the current listing state.", ValidationIssueKind.BusinessRule);
        var version = DraftRules.DecodeVersion(request.ExpectedVersion);
        rules.Require(version is not null, "ExpectedVersion", "version", "A valid review version is required.");
        if (version is not null) rules.Require(version.SequenceEqual(currentVersion), "ExpectedVersion", "stale", "This listing has changed. Review it before trying again.", ValidationIssueKind.BusinessRule);
        if (command == ListingModerationCommand.Restore)
            rules.Require(latestEvent is { Action: "Hide", NewStatus: "Hidden", PreviousStatus: "Published" or "Paused" },
                "Status", "history", "Restore requires a matching Hide event from a permitted listing state.", ValidationIssueKind.BusinessRule);
        issues.AddRange(rules.Result().Issues);
        return new(issues);
    }
    public static ModerationEvent Event(long listingId, string moderatorId, ListingStatus previous, ListingModerationCommand command, string reason, DateTime utc)
    {
        if (!Allows(previous, command)) throw new InvalidOperationException("Invalid listing moderation transition.");
        return new()
        {
            ListingId = listingId,
            ModeratorUserId = moderatorId,
            Action = command.ToString(),
            Reason = reason,
            OccurredAt = utc,
            PreviousStatus = previous.ToString(),
            NewStatus = command == ListingModerationCommand.Hide ? "Hidden" : "Paused"
        };
    }
}
