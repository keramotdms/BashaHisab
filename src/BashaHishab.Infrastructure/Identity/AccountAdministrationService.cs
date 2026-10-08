using System.Data;
using System.Linq.Expressions;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Identity;

public sealed class AccountAdministrationService(
    BashaHishabDbContext database, UserManager<ApplicationUser> users, IAuthenticatedUserContext currentUser,
    IAccountAdministrationValidationService validation, TimeProvider clock) : IAccountAdministrationService
{
    private static readonly Expression<Func<ApplicationUser, AccountSummary>> Summary = user => new(
        user.Id, user.FullName, user.Email, user.PhoneNumber!, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled, user.CreatedAt);

    public async Task<AdministrationResult<AccountPage>> ListAsync(AccountListRequest request, CancellationToken cancellationToken = default)
    {
        var checkedInput = validation.ValidateList(request, await currentUser.GetActorAsync(cancellationToken));
        if (!checkedInput.IsValid) return Failed<AccountPage>(checkedInput);
        var query = database.Users.AsNoTracking();
        if (request.Role.HasValue)
        {
            var role = AccountIdentityRules.RoleValue(request.Role.Value);
            query = query.Where(x => x.PrimaryRole == role);
        }
        if (request.Approval.HasValue)
        {
            var approval = request.Approval.Value.ToString();
            query = query.Where(x => x.ApprovalStatus == approval);
        }
        if (request.Enabled.HasValue) query = query.Where(x => x.IsEnabled == request.Enabled.Value);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.Id).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(Summary).ToListAsync(cancellationToken);
        return Success(new AccountPage(items, total, request));
    }

    public async Task<AdministrationResult<AccountDetail>> GetAsync(string accountId, CancellationToken cancellationToken = default)
    {
        var check = validation.ValidateHistory(new(accountId), await currentUser.GetActorAsync(cancellationToken));
        if (!check.IsValid) return Failed<AccountDetail>(check);
        var account = await database.Users.AsNoTracking().Where(x => x.Id == accountId)
            .Select(x => new AccountDetail(new AccountSummary(x.Id, x.FullName, x.Email, x.PhoneNumber!,
                x.PrimaryRole, x.ApprovalStatus, x.IsEnabled, x.CreatedAt), x.ConcurrencyStamp)).SingleOrDefaultAsync(cancellationToken);
        if (account is null) return Missing<AccountDetail>();
        // Displayed state and review stamp come from the same projection/read.
        return Success(account);
    }

    public async Task<AdministrationResult<AccountHistoryPage>> HistoryAsync(AccountHistoryRequest request, CancellationToken cancellationToken = default)
    {
        var check = validation.ValidateHistory(request, await currentUser.GetActorAsync(cancellationToken));
        if (!check.IsValid) return Failed<AccountHistoryPage>(check);
        if (!await database.Users.AsNoTracking().AnyAsync(x => x.Id == request.AccountId, cancellationToken)) return Missing<AccountHistoryPage>();
        var query = database.Set<AccountLifecycleEvent>().AsNoTracking().Where(x => x.AccountUserId == request.AccountId);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new AccountHistoryItem(x.Id, x.EventType, x.ActorUserId, x.OccurredAt, x.Reason, x.Source,
                x.OperatorIdentifier, x.PreviousRole, x.NewRole, x.PreviousApproval, x.NewApproval, x.PreviousEnabled, x.NewEnabled))
            .ToListAsync(cancellationToken);
        return Success(new AccountHistoryPage(items, total, request));
    }

    public Task<AdministrationResult<AccountCommandReceipt>> ApproveAsync(ApproveAccountRequest request, CancellationToken cancellationToken = default) =>
        ChangeAsync(request.AccountId, (target, actor, at) => validation.PlanApproval(request, target, actor, at), cancellationToken);

    public Task<AdministrationResult<AccountCommandReceipt>> EnableAsync(AccountEnabledRequest request, CancellationToken cancellationToken = default) =>
        ChangeAsync(request.AccountId, (target, actor, at) => validation.PlanEnabled(request, true, target, actor, at), cancellationToken);

    public Task<AdministrationResult<AccountCommandReceipt>> DisableAsync(AccountEnabledRequest request, CancellationToken cancellationToken = default) =>
        ChangeAsync(request.AccountId, (target, actor, at) => validation.PlanEnabled(request, false, target, actor, at), cancellationToken);

    private async Task<AdministrationResult<AccountCommandReceipt>> ChangeAsync(string accountId,
        Func<AccountStateContext, BusinessActor, DateTimeOffset, AccountTransitionPlan> plan, CancellationToken cancellationToken)
    {
        var initialActor = await currentUser.GetActorAsync(cancellationToken);
        var access = validation.ValidateAccess(initialActor);
        if (!access.IsValid) return Failed<AccountCommandReceipt>(access);
        var input = validation.ValidateHistory(new(accountId), initialActor);
        if (!input.IsValid) return Failed<AccountCommandReceipt>(input);

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            // Serializable reads protect actor authorization and target state until commit.
            // Read both account IDs in one consistent order; avoid request-local tracked state.
            var accountIds = new[] { initialActor!.UserId, accountId };
            var authoritative = await database.Users.AsNoTracking().Where(x => accountIds.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync(cancellationToken);
            var actorUser = authoritative.SingleOrDefault(x => x.Id == initialActor.UserId);
            var actor = actorUser is null ? null : AccountIdentityRules.MapActor(actorUser.Id, actorUser.PrimaryRole, actorUser.ApprovalStatus, actorUser.IsEnabled);
            var currentAccess = validation.ValidateAccess(actor);
            if (!currentAccess.IsValid) return Failed<AccountCommandReceipt>(currentAccess);
            var trackedActor = database.Users.Local.FirstOrDefault(x => x.Id == initialActor.UserId);
            if (trackedActor is not null) database.Entry(trackedActor).State = EntityState.Detached;
            var reauthenticated = await currentUser.GetActorAsync(cancellationToken);
            var currentSessionAccess = validation.ValidateAccess(reauthenticated);
            if (!currentSessionAccess.IsValid || reauthenticated!.UserId != initialActor.UserId)
                return Failed<AccountCommandReceipt>(validation.ValidateAccess(null));
            var target = authoritative.SingleOrDefault(x => x.Id == accountId);
            if (target is null) return Missing<AccountCommandReceipt>();
            var mapped = AccountIdentityRules.MapActor(target.Id, target.PrimaryRole, target.ApprovalStatus, target.IsEnabled);
            if (mapped is null) return Conflict<AccountCommandReceipt>("The stored account state is invalid. No change was made.");
            var transition = plan(new(target.Id, mapped.Role, mapped.Approval, target.IsEnabled, target.ConcurrencyStamp), actor!, clock.GetUtcNow());
            if (!transition.Validation.IsValid) return Failed<AccountCommandReceipt>(transition.Validation);

            // The cookie pipeline may already have tracked this user. Attach the freshly read
            // version so UserManager's concurrency check uses the authoritative stamp.
            var tracked = database.Users.Local.FirstOrDefault(x => x.Id == target.Id);
            if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
            // Identity validation queries by username/email before updating. Track this
            // authoritative instance first so those queries cannot load a second copy.
            database.Attach(target);
            target.ApprovalStatus = transition.Approval.ToString();
            target.IsEnabled = transition.IsEnabled;
            var updated = await users.UpdateSecurityStampAsync(target);
            if (!updated.Succeeded)
            {
                if (updated.Errors.Any(x => x.Code == users.ErrorDescriber.ConcurrencyFailure().Code))
                    return Conflict<AccountCommandReceipt>("The account changed. Refresh and review it again.");
                return new(AdministrationOutcome.Invalid, null, new(updated.Errors.Select(x =>
                    new ValidationIssue("Account", x.Code, x.Description, ValidationIssueKind.Input)).ToArray()));
            }
            database.Add(transition.History!);
            if (transition.Moderation is not null) database.Add(transition.Moderation);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Success(new AccountCommandReceipt(target.Id, target.Id == actor!.UserId));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict<AccountCommandReceipt>("The account changed. Refresh and review it again.");
        }
        // Disposal rolls back every unsuccessful path, including history-write failure.
        // No blind retry and no independent account/event commits.
    }

    private static AdministrationResult<T> Success<T>(T value) => new(AdministrationOutcome.Success, value, new([]));
    private static AdministrationResult<T> Missing<T>() => new(AdministrationOutcome.NotFound, default, new([]));
    private static AdministrationResult<T> Conflict<T>(string message) => new(AdministrationOutcome.Conflict, default,
        new([new("Account", "conflict", message, ValidationIssueKind.BusinessRule)]));
    private static AdministrationResult<T> Failed<T>(ValidationResult result)
    {
        var outcome = result.Issues.Any(x => x.Kind == ValidationIssueKind.Forbidden) ? AdministrationOutcome.Forbidden
            : result.Issues.Any(x => x.Kind == ValidationIssueKind.Input) ? AdministrationOutcome.Invalid
            : result.Issues.Any(x => x.Code is "stale" or "already-approved" or "already-in-state") ? AdministrationOutcome.Conflict
            : AdministrationOutcome.Invalid;
        return new(outcome, default, result);
    }
}
