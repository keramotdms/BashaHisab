using System.Data;
using BashaHishab.Application.Advances;
using BashaHishab.Application.Common;
using BashaHishab.Application.Payments;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class LedgerService(BashaHishabDbContext database, TenancyScope scope, FinancialCommands commands, ILedgerValidationService validation) : ILedgerService
{
    public async Task<ModuleResult<LedgerView>> GetAsync(long tenancyId, int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<LedgerView>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<LedgerView>.Failure(check);
        var tenancy = await scope.Visible(actor!).SingleOrDefaultAsync(t => t.Id == tenancyId, cancellationToken);
        if (tenancy is null) return ModuleResult<LedgerView>.Missing();
        var prepaid = database.Set<PrepaidLedgerEntry>().AsNoTracking().Where(e => e.TenancyId == tenancyId)
            .Select(e => new { e.Id, Ledger = "Prepaid", e.EntryType, e.Amount, e.RecordedAt, e.BillId, e.Note });
        var deposits = database.Set<DepositLedgerEntry>().AsNoTracking().Where(e => e.TenancyId == tenancyId)
            .Select(e => new { e.Id, Ledger = "Deposit", e.EntryType, e.Amount, e.RecordedAt, BillId = (long?)null, e.Note });
        var rows = await prepaid.Concat(deposits).OrderByDescending(e => e.RecordedAt).ThenBy(e => e.Ledger).ThenByDescending(e => e.Id).Skip((page - 1) * 25).Take(25).ToListAsync(cancellationToken);
        return ModuleResult<LedgerView>.Success(new(tenancyId, await scope.PrepaidAsync(tenancyId, cancellationToken), await scope.DepositAsync(tenancyId, cancellationToken),
            rows.Select(e => new LedgerEntryView(e.Ledger, e.EntryType, e.Amount, e.RecordedAt, e.BillId, e.Note)).ToList(), tenancy.Status, page,
            await prepaid.LongCountAsync(cancellationToken) + await deposits.LongCountAsync(cancellationToken)));
    }
    public Task<ModuleResult<long>> PrepaidAsync(PrepaidRequest request, CancellationToken cancellationToken = default) => WriteAsync(request, null, cancellationToken);
    public Task<ModuleResult<long>> DepositAsync(DepositRequest request, CancellationToken cancellationToken = default) => WriteAsync(null, request, cancellationToken);
    private async Task<ModuleResult<long>> WriteAsync(PrepaidRequest? prepaid, DepositRequest? deposit, CancellationToken token)
    {
        var actor = await scope.ActorAsync(token);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var id = prepaid?.TenancyId ?? deposit!.TenancyId;
        if (!await scope.Visible(actor!).AnyAsync(t => t.Id == id, token)) return ModuleResult<long>.Missing();
        var key = prepaid?.IdempotencyKey ?? deposit!.IdempotencyKey;
        var operation = prepaid is not null ? prepaid.Type switch { PrepaidEntryType.Received => "ReceivePrepaid", PrepaidEntryType.Applied => "ApplyPrepaid", _ => "RefundPrepaid" }
            : deposit!.Type == DepositEntryType.Received ? "ReceiveDeposit" : "RefundDeposit";
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        await scope.LockAsync(id, prepaid?.BillId, token);
        actor = await scope.ActorAsync(token);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != BashaHishab.Domain.Accounts.AccountRole.Landlord || !await scope.Visible(actor).AnyAsync(t => t.Id == id, token)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var fingerprint = FinancialCommands.Fingerprint(new { Prepaid = prepaid, Deposit = deposit });
        var replay = await commands.FindAsync(actor.UserId, operation, key, token);
        if (replay is not null)
        {
            var match = FinancialCommands.Match(replay, fingerprint);
            return match.IsValid ? ModuleResult<long>.Success((prepaid is not null ? replay.ResultPrepaidEntryId : replay.ResultDepositEntryId)!.Value) : ModuleResult<long>.Failure(match);
        }
        var tenancy = await scope.ContextAsync(id, token);
        BillTargetContext? bill = null;
        if (prepaid?.BillId is { } billId)
        {
            var target = await database.Set<Bill>().SingleOrDefaultAsync(b => b.Id == billId, token);
            if (target is null) return ModuleResult<long>.Missing();
            bill = new(target.Id, target.TenancyId, await scope.OutstandingAsync(target.Id, token));
        }
        var context = new LedgerContext(tenancy!, await scope.PrepaidAsync(id, token), await scope.DepositAsync(id, token), bill);
        var check = prepaid is not null ? validation.ValidatePrepaid(prepaid, context, actor) : validation.ValidateDeposit(deposit!, context, actor);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        long result;
        if (prepaid is not null)
        {
            var entry = new PrepaidLedgerEntry { TenancyId = id, BillId = prepaid.BillId, EntryType = prepaid.Type.ToString().ToLowerInvariant(), Amount = prepaid.Amount!.Value, Note = prepaid.Note, RecordedByUserId = actor.UserId, RecordedAt = scope.Now };
            database.Add(entry);
            await database.SaveChangesAsync(token);
            result = entry.Id;
            database.Add(new FinancialActivity { PrepaidEntryId = result, EventType = "Prepaid" + prepaid.Type, ActorUserId = actor.UserId, OccurredAt = scope.Now, Amount = entry.Amount });
            if (prepaid.Type == PrepaidEntryType.Applied) database.Add(new BillActivity { BillId = prepaid.BillId!.Value, PrepaidEntryId = result, EventType = "PrepaidApplied", ActorUserId = actor.UserId, OccurredAt = scope.Now, Amount = entry.Amount });
            commands.Complete(actor.UserId, operation, key, fingerprint, id, prepaid.BillId, prepaid: result);
        }
        else
        {
            var entry = new DepositLedgerEntry { TenancyId = id, EntryType = deposit!.Type.ToString().ToLowerInvariant(), Amount = deposit.Amount!.Value, Note = deposit.Note, RecordedByUserId = actor.UserId, RecordedAt = scope.Now };
            database.Add(entry);
            await database.SaveChangesAsync(token);
            result = entry.Id;
            database.Add(new FinancialActivity { DepositEntryId = result, EventType = "Deposit" + deposit.Type, ActorUserId = actor.UserId, OccurredAt = scope.Now, Amount = entry.Amount });
            commands.Complete(actor.UserId, operation, key, fingerprint, id, null, deposit: result);
        }
        await database.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return ModuleResult<long>.Success(result);
    }
}
