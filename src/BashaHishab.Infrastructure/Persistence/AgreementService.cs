using System.Data;
using BashaHishab.Application.Common;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Tenancies;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class AgreementService(BashaHishabDbContext database, TenancyScope scope) : IAgreementService
{
    public async Task<ModuleResult<IReadOnlyList<AgreementView>>> ListAsync(long tenancyId, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<IReadOnlyList<AgreementView>>.Failure(TenancyScope.Forbidden);
        if (!await scope.Visible(actor!).AnyAsync(t => t.Id == tenancyId, cancellationToken)) return ModuleResult<IReadOnlyList<AgreementView>>.Missing();
        var context = await scope.ContextAsync(tenancyId, cancellationToken);
        var rows = await database.Set<TenancyAgreement>().AsNoTracking().Where(a => a.TenancyId == tenancyId && a.Kind == "DueDateChange").OrderByDescending(a => a.Id).Take(100).ToListAsync(cancellationToken);
        var ids = rows.Select(a => a.Id).ToList();
        var acceptances = await database.Set<AgreementAcceptance>().AsNoTracking().Where(a => ids.Contains(a.AgreementId)).ToListAsync(cancellationToken);
        return ModuleResult<IReadOnlyList<AgreementView>>.Success(rows.Select(a => new AgreementView(a.Id, a.TenancyId, a.BillId!.Value, a.AgreementText, a.PreviousDueDate, a.ProposedDueDate,
            acceptances.Any(x => x.AgreementId == a.Id && x.ParticipantUserId == a.TenantPartyId), acceptances.Any(x => x.AgreementId == a.Id && x.ParticipantUserId == a.LandlordPartyId), a.AppliedAt.HasValue, Convert.ToBase64String(a.RowVersion),
            context!.Status == TenancyStatus.Active && !a.AppliedAt.HasValue && !acceptances.Any(x => x.AgreementId == a.Id && x.ParticipantUserId == actor!.UserId))).ToList());
    }
    public async Task<ModuleResult<long>> CreateAsync(DueDateAgreementRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 2000 || request.ProposedDueDate is null) return ModuleResult<long>.Failure(ModuleRules.Error("Agreement", "input", "Provide a due date and nonblank agreement text of at most 2000 characters."));
        var bill = await database.Set<Bill>().AsNoTracking().Where(b => b.Id == request.BillId && scope.Visible(actor!).Any(t => t.Id == b.TenancyId)).SingleOrDefaultAsync(cancellationToken);
        if (bill is null) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(bill.TenancyId, bill.Id, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || !await scope.Visible(actor!).AnyAsync(t => t.Id == bill.TenancyId, cancellationToken)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var context = await scope.ContextAsync(bill.TenancyId, cancellationToken);
        if (context!.Status != TenancyStatus.Active) return ModuleResult<long>.Failure(ModuleRules.Error("Tenancy", "readOnly", "Due-date proposals require an Active tenancy.", ValidationIssueKind.BusinessRule));
        var current = await database.Set<Bill>().SingleAsync(b => b.Id == bill.Id, cancellationToken);
        var agreement = new TenancyAgreement
        {
            TenancyId = bill.TenancyId,
            BillId = bill.Id,
            Kind = "DueDateChange",
            AgreementText = request.Text,
            InitiatedByUserId = actor!.UserId,
            TenantPartyId = context.TenantId,
            LandlordPartyId = context.LandlordId,
            PreviousDueDate = current.DueDate,
            ProposedDueDate = request.ProposedDueDate,
            CreatedAt = scope.Now
        };
        database.Add(agreement);
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(agreement.Id);
    }
    public async Task<ModuleResult<long>> AcceptAsync(long id, string version, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var preview = await database.Set<TenancyAgreement>().AsNoTracking().SingleOrDefaultAsync(a => a.Id == id && a.Kind == "DueDateChange" && scope.Visible(actor!).Any(t => t.Id == a.TenancyId), cancellationToken);
        if (preview is null) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(preview.TenancyId, preview.BillId, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || !await scope.Visible(actor!).AnyAsync(t => t.Id == preview.TenancyId, cancellationToken)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var context = await scope.ContextAsync(preview.TenancyId, cancellationToken);
        var row = await database.Set<TenancyAgreement>().SingleAsync(a => a.Id == id, cancellationToken);
        var check = ModuleRules.Stale(version, row.RowVersion);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        if (context!.Status != TenancyStatus.Active || row.AppliedAt is not null || row.LandlordPartyId != context.LandlordId || row.TenantPartyId != context.TenantId)
            return ModuleResult<long>.Failure(ModuleRules.Error("Agreement", "stale", "This proposal is no longer eligible for acceptance.", ValidationIssueKind.BusinessRule));
        var bill = await database.Set<Bill>().SingleAsync(b => b.Id == row.BillId, cancellationToken);
        if (bill.TenancyId != row.TenancyId || bill.DueDate != row.PreviousDueDate) return ModuleResult<long>.Failure(ModuleRules.Error("Agreement", "stale", "The bill changed. A new agreement is required.", ValidationIssueKind.BusinessRule));
        if (await database.Set<AgreementAcceptance>().AnyAsync(a => a.AgreementId == id && a.ParticipantUserId == actor!.UserId, cancellationToken))
            return ModuleResult<long>.Failure(ModuleRules.Error("Agreement", "accepted", "You have already accepted this proposal.", ValidationIssueKind.BusinessRule));
        database.Add(new AgreementAcceptance { AgreementId = id, ParticipantUserId = actor!.UserId, AcceptedAt = scope.Now });
        // Save the separate acceptance and apply both-party agreement in the same serialized transaction.
        await database.SaveChangesAsync(cancellationToken);
        var both = await database.Set<AgreementAcceptance>().CountAsync(a => a.AgreementId == id && (a.ParticipantUserId == context.TenantId || a.ParticipantUserId == context.LandlordId), cancellationToken) == 2;
        if (both)
        {
            bill.DueDate = row.ProposedDueDate!.Value;
            row.AppliedAt = scope.Now;
            database.Add(new BillActivity
            {
                BillId = bill.Id,
                AgreementId = id,
                EventType = "DueDateChanged",
                ActorUserId = actor.UserId,
                OccurredAt = scope.Now,
                PreviousDueDate = row.PreviousDueDate,
                NewDueDate = row.ProposedDueDate
            });
            await database.SaveChangesAsync(cancellationToken);
        }
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(row.TenancyId);
    }
}
