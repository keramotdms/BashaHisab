using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Administration;

public sealed record AccountCounts
{
    public long Total { get; init; }
    public long Admin { get; init; }
    public long Landlord { get; init; }
    public long Tenant { get; init; }
    public long PendingApproval { get; init; }
    public long Approved { get; init; }
    public long Enabled { get; init; }
    public long Disabled { get; init; }
}
public sealed record ListingCounts
{
    public long Total { get; init; }
    public long Draft { get; init; }
    public long Published { get; init; }
    public long Paused { get; init; }
    public long Closed { get; init; }
    public long Hidden { get; init; }
}
public sealed record AdminSystemOverview(AccountCounts Accounts, long Properties, long Units, ListingCounts Listings, long ListingImages);
public enum SystemOverviewOutcome { Success, Forbidden }
public sealed record SystemOverviewResult(SystemOverviewOutcome Outcome, AdminSystemOverview? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == SystemOverviewOutcome.Success;
}
public interface ISystemOverviewService
{
    Task<SystemOverviewResult> GetAsync(CancellationToken cancellationToken = default);
}
public static class SystemOverviewRules
{
    public static ValidationResult Access(BusinessActor? actor)
    {
        var rules = new Rules();
        rules.Require(AccountPermissions.Allows(actor, AccountPermissions.SystemCounts) && !string.IsNullOrWhiteSpace(actor?.UserId),
            "Actor", "permission", "An approved, enabled Admin with system counts permission is required.", ValidationIssueKind.Forbidden);
        return rules.Result();
    }
}
