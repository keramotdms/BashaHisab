using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;

namespace BashaHishab.Application.Administration;

public sealed class AccountAdministrationValidationService : IAccountAdministrationValidationService
{
    public ValidationResult ValidateAccess(BusinessActor? actor) => Access(actor).Result();

    public ValidationResult ValidateList(AccountListRequest request, BusinessActor? actor)
    {
        var rules = Access(actor);
        Page(rules, request.Page, request.PageSize);
        if (request.Role.HasValue) rules.Known(request.Role.Value, nameof(request.Role));
        if (request.Approval.HasValue) rules.Known(request.Approval.Value, nameof(request.Approval));
        return rules.Result();
    }

    public ValidationResult ValidateHistory(AccountHistoryRequest request, BusinessActor? actor)
    {
        var rules = Access(actor);
        rules.Text(request.AccountId, nameof(request.AccountId), 450);
        Page(rules, request.Page, request.PageSize);
        return rules.Result();
    }

    public AccountTransitionPlan PlanApproval(ApproveAccountRequest request, AccountStateContext target, BusinessActor? actor, DateTimeOffset occurredAt)
    {
        var rules = Transition(request.AccountId, request.ExpectedConcurrencyStamp, target, actor);
        rules.Require(target.Approval == AccountApproval.PendingApproval, "Approval", "already-approved",
            "The account is already approved. Refresh the account before acting.", ValidationIssueKind.BusinessRule);
        var result = rules.Result();
        return new(result, result.IsValid ? AccountApproval.Approved : target.Approval, target.IsEnabled,
            result.IsValid ? Event(target, actor!, occurredAt, "Approved", AccountApproval.Approved, target.IsEnabled, null) : null, null);
    }

    public AccountTransitionPlan PlanEnabled(AccountEnabledRequest request, bool enabled, AccountStateContext target, BusinessActor? actor, DateTimeOffset occurredAt)
    {
        var rules = Transition(request.AccountId, request.ExpectedConcurrencyStamp, target, actor);
        rules.Text(request.Reason, nameof(request.Reason), 500);
        rules.Require(target.IsEnabled != enabled, "IsEnabled", "already-in-state",
            "The account is already in the requested state. Refresh before acting.", ValidationIssueKind.BusinessRule);
        var result = rules.Result();
        return new(result, target.Approval, result.IsValid ? enabled : target.IsEnabled,
            result.IsValid ? Event(target, actor!, occurredAt, enabled ? "Enabled" : "Disabled", target.Approval, enabled, request.Reason) : null,
            result.IsValid ? new ModerationEvent
            {
                AccountUserId = target.Id,
                ModeratorUserId = actor!.UserId,
                OccurredAt = occurredAt.UtcDateTime,
                Action = enabled ? "Enable" : "Disable",
                Reason = request.Reason!,
                PreviousEnabled = target.IsEnabled,
                NewEnabled = enabled
            } : null);
    }

    private static Rules Access(BusinessActor? actor)
    {
        var rules = new Rules();
        rules.Require(AccountPermissions.Allows(actor, AccountPermissions.AccountAdministration), "Actor", "permission",
            "An approved, enabled Admin account is required.", ValidationIssueKind.Forbidden);
        return rules;
    }

    private static void Page(Rules rules, int page, int pageSize)
    {
        // Technical bounded query sizes, not a maximum account population.
        rules.Require(pageSize is >= 1 and <= 100, "PageSize", "range", "Page size must be between 1 and 100.");
        rules.Require(page >= 1 && (long)(page - 1) * pageSize <= int.MaxValue, "Page", "range", "Use a valid page number.");
    }

    private static Rules Transition(string id, string stamp, AccountStateContext target, BusinessActor? actor)
    {
        var rules = Access(actor);
        rules.Text(id, "AccountId", 450);
        rules.Text(stamp, "ExpectedConcurrencyStamp");
        rules.Require(id == target.Id, "AccountId", "target", "Account context does not match the request.", ValidationIssueKind.BusinessRule);
        rules.Known(target.Role, "PrimaryRole");
        rules.Known(target.Approval, "Approval");
        rules.Require(!string.IsNullOrWhiteSpace(target.ConcurrencyStamp) && stamp == target.ConcurrencyStamp,
            "ExpectedConcurrencyStamp", "stale", "The account changed. Refresh and review it again.", ValidationIssueKind.BusinessRule);
        return rules;
    }

    private static AccountLifecycleEvent Event(AccountStateContext target, BusinessActor actor, DateTimeOffset instant,
        string eventType, AccountApproval approval, bool enabled, string? reason) => new()
        {
            AccountUserId = target.Id,
            ActorUserId = actor.UserId,
            OccurredAt = instant.UtcDateTime,
            EventType = eventType,
            Source = "Application",
            Reason = reason,
            PreviousRole = AccountIdentityRules.RoleValue(target.Role),
            NewRole = AccountIdentityRules.RoleValue(target.Role),
            PreviousApproval = target.Approval.ToString(),
            NewApproval = approval.ToString(),
            PreviousEnabled = target.IsEnabled,
            NewEnabled = enabled
        };
}
