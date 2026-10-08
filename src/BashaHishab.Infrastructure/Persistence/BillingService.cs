using System.Data;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Common;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class BillingService(BashaHishabDbContext database, TenancyScope scope, IBillingValidationService validation) : IBillingService
{
    private IQueryable<Bill> Visible(BusinessActor actor) => database.Set<Bill>().AsNoTracking().Where(b => scope.Visible(actor).Any(t => t.Id == b.TenancyId));
    private sealed record BillBalance(long Id, long TenancyId, DateOnly Month, DateOnly DueDate, decimal Total, decimal Allocated, string TenancyStatus);
    private IQueryable<BillBalance> Balances(IQueryable<Bill> query) => query.Select(b => new BillBalance(b.Id, b.TenancyId, b.BillingMonth, b.DueDate,
        database.Set<BillItem>().Where(i => i.BillId == b.Id).Sum(i => (decimal?)i.Amount) ?? 0m,
        (database.Set<PaymentAllocation>().Where(a => a.BillId == b.Id).Sum(a => (decimal?)a.Amount) ?? 0m)
        + (database.Set<BashaHishab.Domain.Advances.PrepaidLedgerEntry>().Where(e => e.BillId == b.Id && e.EntryType == "applied").Sum(e => (decimal?)e.Amount) ?? 0m),
        database.Set<BashaHishab.Domain.Tenancies.Tenancy>().Where(t => t.Id == b.TenancyId).Select(t => t.Status).First()));
    private BillSummary Summary(BillBalance bill)
    {
        var state = validation.CalculateBalance(new(bill.Total, bill.Allocated, bill.DueDate, scope.Today));
        if (!state.Validation.IsValid) throw new InvalidOperationException("Stored bill balance violates the approved invariant.");
        return new(bill.Id, bill.TenancyId, bill.Month, bill.DueDate, bill.Total, bill.Allocated, bill.Total - bill.Allocated, state.PaymentState!.Value.ToString(), state.DueState!.Value.ToString(), bill.TenancyStatus);
    }
    public async Task<ModuleResult<ModulePage<BillSummary>>> ListAsync(int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<ModulePage<BillSummary>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<BillSummary>>.Failure(check);
        var query = Visible(actor!);
        var total = await query.LongCountAsync(cancellationToken);
        var rows = await Balances(query.OrderByDescending(b => b.BillingMonth).ThenByDescending(b => b.Id).Skip((page - 1) * 25).Take(25)).ToListAsync(cancellationToken);
        var items = rows.Select(Summary).ToList();
        return ModuleResult<ModulePage<BillSummary>>.Success(new(items, total, page));
    }
    public async Task<ModuleResult<BillDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<BillDetails>.Failure(TenancyScope.Forbidden);
        var row = await Balances(Visible(actor!).Where(b => b.Id == id)).SingleOrDefaultAsync(cancellationToken);
        if (row is null) return ModuleResult<BillDetails>.Missing();
        var lines = await database.Set<BillItem>().AsNoTracking().Where(i => i.BillId == id).OrderBy(i => i.Id).ToListAsync(cancellationToken);
        var history = await database.Set<BillActivity>().AsNoTracking().Where(h => h.BillId == id).OrderBy(h => h.OccurredAt).ThenBy(h => h.Id)
            .Select(h => new ActivityView(h.EventType, h.OccurredAt, null, null, h.Reason)).Take(250).ToListAsync(cancellationToken);
        return ModuleResult<BillDetails>.Success(new(Summary(row), lines.Select(i => new BillLineRequest(Enum.Parse<ChargeType>(i.ChargeType, true), i.Description, i.Amount)).ToList(), history));
    }
    public async Task<ModuleResult<long>> CreateAsync(BillRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        if (!await scope.Visible(actor).AnyAsync(t => t.Id == request.TenancyId, cancellationToken)) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(request.TenancyId, null, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var context = await scope.ContextAsync(request.TenancyId, cancellationToken);
        var duplicate = await database.Set<Bill>().AnyAsync(b => b.TenancyId == request.TenancyId && b.BillingMonth == request.BillingMonth, cancellationToken);
        var check = validation.ValidateBill(request, new(context!, duplicate), actor!);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var bill = new Bill { TenancyId = request.TenancyId, BillingMonth = request.BillingMonth!.Value, DueDate = request.DueDate!.Value, CreatedAt = scope.Now };
        database.Add(bill);
        await database.SaveChangesAsync(cancellationToken);
        foreach (var line in request.Lines!) database.Add(new BillItem { BillId = bill.Id, ChargeType = line!.Type.ToString().ToLowerInvariant(), Description = line.Description!, Amount = line.Amount!.Value });
        database.Add(new BillActivity { BillId = bill.Id, EventType = "Created", ActorUserId = actor!.UserId, OccurredAt = scope.Now });
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(bill.Id);
    }
}
