using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;

namespace BashaHishab.Application.Administration;

public sealed record AccountListRequest(int Page = 1, int PageSize = 25, AccountRole? Role = null,
    AccountApproval? Approval = null, bool? Enabled = null);
public sealed record AccountHistoryRequest(string AccountId, int Page = 1, int PageSize = 25);
public sealed record ApproveAccountRequest(string AccountId, string ExpectedConcurrencyStamp);
public sealed record AccountEnabledRequest(string AccountId, string ExpectedConcurrencyStamp, string? Reason);

// Authoritative state from Identity storage, never an externally bound command.
public sealed record AccountStateContext(string Id, AccountRole Role, AccountApproval Approval, bool IsEnabled, string? ConcurrencyStamp);
public sealed record AccountSummary(string Id, string FullName, string? Email, string PhoneNumber,
    string PrimaryRole, string ApprovalStatus, bool IsEnabled, DateTime CreatedAt);
public sealed record AccountDetail(AccountSummary Account, string? ConcurrencyStamp);
public sealed record AccountHistoryItem(long Id, string EventType, string? ActorUserId, DateTime OccurredAt,
    string? Reason, string Source, string? OperatorIdentifier, string? PreviousRole, string? NewRole,
    string? PreviousApproval, string? NewApproval, bool? PreviousEnabled, bool? NewEnabled);
public sealed record AccountPage(IReadOnlyList<AccountSummary> Items, long Total, AccountListRequest Query);
public sealed record AccountHistoryPage(IReadOnlyList<AccountHistoryItem> Items, long Total, AccountHistoryRequest Query);
public sealed record AccountCommandReceipt(string AccountId, bool CurrentSessionInvalidated);

public enum AdministrationOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record AdministrationResult<T>(AdministrationOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == AdministrationOutcome.Success;
}

// A plan validates a proposed transition; only the persistence adapter commits it.
public sealed record AccountTransitionPlan(ValidationResult Validation, AccountApproval Approval, bool IsEnabled,
    AccountLifecycleEvent? History, ModerationEvent? Moderation);

public interface IAccountAdministrationValidationService
{
    ValidationResult ValidateAccess(BusinessActor? actor);
    ValidationResult ValidateList(AccountListRequest request, BusinessActor? actor);
    ValidationResult ValidateHistory(AccountHistoryRequest request, BusinessActor? actor);
    AccountTransitionPlan PlanApproval(ApproveAccountRequest request, AccountStateContext target, BusinessActor? actor, DateTimeOffset occurredAt);
    AccountTransitionPlan PlanEnabled(AccountEnabledRequest request, bool enabled, AccountStateContext target, BusinessActor? actor, DateTimeOffset occurredAt);
}

public interface IAccountAdministrationService
{
    Task<AdministrationResult<AccountPage>> ListAsync(AccountListRequest request, CancellationToken cancellationToken = default);
    Task<AdministrationResult<AccountDetail>> GetAsync(string accountId, CancellationToken cancellationToken = default);
    Task<AdministrationResult<AccountHistoryPage>> HistoryAsync(AccountHistoryRequest request, CancellationToken cancellationToken = default);
    Task<AdministrationResult<AccountCommandReceipt>> ApproveAsync(ApproveAccountRequest request, CancellationToken cancellationToken = default);
    Task<AdministrationResult<AccountCommandReceipt>> EnableAsync(AccountEnabledRequest request, CancellationToken cancellationToken = default);
    Task<AdministrationResult<AccountCommandReceipt>> DisableAsync(AccountEnabledRequest request, CancellationToken cancellationToken = default);
}
