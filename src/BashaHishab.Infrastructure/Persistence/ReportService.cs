using BashaHishab.Application.Common;
using BashaHishab.Application.Reports;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Maintenance;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class ReportService(BashaHishabDbContext database, TenancyScope scope) : IReportService
{
    public async Task<ModuleResult<CollectionsReport>> CollectionsAsync(DateOnly month, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<CollectionsReport>.Failure(TenancyScope.Forbidden);
        if (month.Day != 1 || month.Year >= 9999) return ModuleResult<CollectionsReport>.Failure(ModuleRules.Error("Month", "month", "Choose the first day of a valid reporting month."));
        var (start, end) = ReportRules.MonthUtc(month);
        var tenancies = scope.Visible(actor);
        var payments = await database.Set<PaymentSubmission>().Where(p => tenancies.Any(t => t.Id == p.TenancyId) && p.Status == "confirmed" && p.ReviewedAt >= start && p.ReviewedAt < end)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        var prepaid = database.Set<PrepaidLedgerEntry>().Where(e => tenancies.Any(t => t.Id == e.TenancyId) && e.RecordedAt >= start && e.RecordedAt < end);
        var deposits = database.Set<DepositLedgerEntry>().Where(e => tenancies.Any(t => t.Id == e.TenancyId) && e.RecordedAt >= start && e.RecordedAt < end);
        var received = await prepaid.Where(e => e.EntryType == "received").SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        var refunds = await prepaid.Where(e => e.EntryType == "refunded").SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        var depositReceived = await deposits.Where(e => e.EntryType == "received").SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        var depositRefunded = await deposits.Where(e => e.EntryType == "refunded").SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        return ModuleResult<CollectionsReport>.Success(new(month, payments, received, refunds, depositReceived, depositRefunded));
    }
    public async Task<ModuleResult<ModulePage<PayoutWarning>>> WarningsAsync(int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (actor is not { IsEnabled: true, Approval: AccountApproval.Approved, Role: AccountRole.Admin or AccountRole.Landlord }) return ModuleResult<ModulePage<PayoutWarning>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<PayoutWarning>>.Failure(check);
        var tenancies = actor.Role == AccountRole.Admin ? database.Set<Tenancy>().AsNoTracking() : scope.Visible(actor);
        var query = from t in tenancies
                    where t.Status == "Closed"
                    join u in database.Set<Unit>() on t.UnitId equals u.Id
                    join p in database.Set<Property>() on u.PropertyId equals p.Id
                    let prepaid = database.Set<PrepaidLedgerEntry>().Where(e => e.TenancyId == t.Id).Sum(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount)) ?? 0m
                    let deposit = database.Set<DepositLedgerEntry>().Where(e => e.TenancyId == t.Id).Sum(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount)) ?? 0m
                    where prepaid > 0 || deposit > 0
                    orderby t.Id descending
                    select new { t.Id, Property = p.Name, Unit = u.UnitLabel, Prepaid = prepaid, Deposit = deposit, t.ClosedAt };
        var total = await query.LongCountAsync(cancellationToken);
        var rows = await query.Skip((page - 1) * 25).Take(25).ToListAsync(cancellationToken);
        return ModuleResult<ModulePage<PayoutWarning>>.Success(new(rows.Select(r => new PayoutWarning(r.Id, r.Property, r.Unit, r.Prepaid, r.Deposit, r.ClosedAt)).ToList(), total, page));
    }
    public async Task<ModuleResult<RentalOverview>> OverviewAsync(CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<RentalOverview>.Failure(TenancyScope.Forbidden);
        var tenancies = scope.Visible(actor!);
        var active = await tenancies.CountAsync(t => t.Status == "Active", cancellationToken);
        var maintenance = await database.Set<MaintenanceRequest>().CountAsync(r => tenancies.Any(t => t.Id == r.TenancyId) && r.Status != "resolved", cancellationToken);
        var bills = database.Set<Bill>().Where(b => tenancies.Any(t => t.Id == b.TenancyId));
        var total = await database.Set<BillItem>().Where(i => bills.Any(b => b.Id == i.BillId)).SumAsync(i => (decimal?)i.Amount, cancellationToken) ?? 0m;
        var allocated = await database.Set<PaymentAllocation>().Where(a => bills.Any(b => b.Id == a.BillId)).SumAsync(a => (decimal?)a.Amount, cancellationToken) ?? 0m;
        var applied = await database.Set<PrepaidLedgerEntry>().Where(e => e.EntryType == "applied" && bills.Any(b => b.Id == e.BillId)).SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        var prepaid = await database.Set<PrepaidLedgerEntry>().Where(e => tenancies.Any(t => t.Id == e.TenancyId)).SumAsync(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount), cancellationToken) ?? 0m;
        var deposit = await database.Set<DepositLedgerEntry>().Where(e => tenancies.Any(t => t.Id == e.TenancyId)).SumAsync(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount), cancellationToken) ?? 0m;
        return ModuleResult<RentalOverview>.Success(new(active, maintenance, total - allocated - applied, prepaid, deposit));
    }
}
