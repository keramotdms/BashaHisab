using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Inquiries;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Identity;

public sealed class RoleChangeService(BashaHishabDbContext database, UserManager<ApplicationUser> users, TenancyScope scope) : IRoleChangeService
{
    public async Task<ModuleResult<string>> ChangeAsync(RoleChangeRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!AccountPermissions.Allows(actor, AccountPermissions.AccountAdministration)) return ModuleResult<string>.Failure(TenancyScope.Forbidden);
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        // Stable account ordering avoids cross-account role-change deadlocks.
        var ids = new[] { actor!.UserId, request.AccountId }.Distinct().Order(StringComparer.Ordinal).ToArray();
        foreach (var id in ids) await database.Users.FromSqlInterpolated($"SELECT * FROM dbo.AspNetUsers WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!AccountPermissions.Allows(actor, AccountPermissions.AccountAdministration)) return ModuleResult<string>.Failure(TenancyScope.Forbidden);
        var target = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == request.AccountId, cancellationToken);
        if (target is null) return ModuleResult<string>.Missing();
        if (!AccountIdentityRules.TryRole(target.PrimaryRole, out var role) || target.ConcurrencyStamp != request.ExpectedConcurrencyStamp)
            return ModuleResult<string>.Failure(ModuleRules.Error("Account", "stale", "Refresh and review this account again.", ValidationIssueKind.BusinessRule));
        var contexts = database.Set<Tenancy>().Where(t => t.TenantId == target.Id || database.Set<Unit>().Any(u => u.Id == t.UnitId && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == target.Id)));
        var blockers = new List<string>();
        if (await contexts.AnyAsync(t => t.Status == "Pending" || t.Status == "Active", cancellationToken)) blockers.Add("Pending or Active tenancies remain.");
        if (await database.Set<Property>().AnyAsync(p => p.LandlordId == target.Id, cancellationToken)) blockers.Add("Owned properties, units or listings remain.");
        if (await database.Set<PaymentSubmission>().AnyAsync(p => contexts.Any(t => t.Id == p.TenancyId) && p.Status == "submitted", cancellationToken)) blockers.Add("Pending payment submissions remain.");
        var outstanding = from b in database.Set<Bill>()
                          where contexts.Any(t => t.Id == b.TenancyId)
                          let total = database.Set<BillItem>().Where(i => i.BillId == b.Id).Sum(i => (decimal?)i.Amount) ?? 0m
                          let allocated = database.Set<PaymentAllocation>().Where(a => a.BillId == b.Id).Sum(a => (decimal?)a.Amount) ?? 0m
                          let prepaid = database.Set<PrepaidLedgerEntry>().Where(e => e.BillId == b.Id && e.EntryType == "applied").Sum(e => (decimal?)e.Amount) ?? 0m
                          where total - allocated - prepaid > 0
                          select b.Id;
        if (await outstanding.AnyAsync(cancellationToken)) blockers.Add("Outstanding bills remain.");
        if (await contexts.AnyAsync(t => (database.Set<PrepaidLedgerEntry>().Where(e => e.TenancyId == t.Id).Sum(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount)) ?? 0m) > 0 ||
            (database.Set<DepositLedgerEntry>().Where(e => e.TenancyId == t.Id).Sum(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount)) ?? 0m) > 0, cancellationToken)) blockers.Add("Positive prepaid/deposit balances remain.");
        if (await database.Set<ListingInquiry>().AnyAsync(i => i.Status == "Open" && (i.TenantUserId == target.Id || database.Set<RentalListing>().Any(l => l.Id == i.ListingId &&
            database.Set<Unit>().Any(u => u.Id == l.UnitId && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == target.Id)))), cancellationToken)) blockers.Add("Open inquiries remain.");
        var check = RoleChangeRules.Validate(request, role, blockers);
        if (!check.IsValid) return ModuleResult<string>.Failure(check);
        var tracked = database.Users.Local.FirstOrDefault(u => u.Id == target.Id);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        database.Attach(target);
        var before = target.PrimaryRole;
        var beforeApproval = target.ApprovalStatus;
        target.PrimaryRole = AccountIdentityRules.RoleValue(request.NewRole);
        target.ApprovalStatus = "Approved";
        var changed = await users.UpdateSecurityStampAsync(target);
        if (!changed.Succeeded) return ModuleResult<string>.Failure(ModuleRules.Error("Account", "update", "The account changed or failed Identity validation. No role change was committed.", ValidationIssueKind.BusinessRule));
        database.Add(new AccountLifecycleEvent
        {
            AccountUserId = target.Id,
            ActorUserId = actor!.UserId,
            Source = "Application",
            EventType = "RoleChanged",
            OccurredAt = scope.Now,
            Reason = request.Reason,
            PreviousRole = before,
            NewRole = target.PrimaryRole,
            NewApproval = "Approved",
            PreviousApproval = beforeApproval,
            PreviousEnabled = target.IsEnabled,
            NewEnabled = target.IsEnabled
        });
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<string>.Success(target.Id);
    }
}
