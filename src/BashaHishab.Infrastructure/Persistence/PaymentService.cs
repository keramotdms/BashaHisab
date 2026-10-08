using System.Data;
using BashaHishab.Application.Common;
using BashaHishab.Application.Payments;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class PaymentService(BashaHishabDbContext database, TenancyScope scope, FinancialCommands commands,
    IPaymentValidationService validation) : IPaymentService
{
    private IQueryable<PaymentSubmission> Visible(BusinessActor actor) => database.Set<PaymentSubmission>().AsNoTracking().Where(p =>
        scope.Visible(actor).Any(t => t.Id == p.TenancyId) || (actor.Role == AccountRole.Admin &&
        database.Set<BashaHishab.Domain.Tenancies.Tenancy>().Any(t => t.Id == p.TenancyId && database.Set<Unit>().Any(u => u.Id == t.UnitId &&
        database.Set<Property>().Any(r => r.Id == u.PropertyId && r.LandlordId == p.SubmittedByUserId)))));
    private static bool ActorAllowed(BusinessActor? actor) => actor is { IsEnabled: true, Approval: AccountApproval.Approved };
    public async Task<ModuleResult<ModulePage<PaymentView>>> ListAsync(int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!ActorAllowed(actor)) return ModuleResult<ModulePage<PaymentView>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<PaymentView>>.Failure(check);
        var query = Visible(actor!);
        var total = await query.LongCountAsync(cancellationToken);
        var rows = await query.OrderByDescending(p => p.Id).Skip((page - 1) * 25).Take(25).ToListAsync(cancellationToken);
        var items = new List<PaymentView>();
        foreach (var p in rows)
        {
            var context = await scope.ContextAsync(p.TenancyId, cancellationToken);
            var canReview = p.Status == "submitted" && context!.Status == BashaHishab.Domain.Tenancies.TenancyStatus.Active && actor!.UserId != p.SubmittedByUserId &&
                ((actor.Role == AccountRole.Landlord && actor.UserId == context.LandlordId && p.SubmittedByUserId == context.TenantId) ||
                 (actor.Role == AccountRole.Admin && p.SubmittedByUserId == context.LandlordId));
            items.Add(new(p.Id, p.TenancyId, p.TargetBillId, p.Amount, p.PaymentDate, p.Method, p.Status, canReview, p.ConfirmationNote, p.RejectionReason, p.ReviewedAt, Convert.ToBase64String(p.RowVersion)));
        }
        return ModuleResult<ModulePage<PaymentView>>.Success(new(items, total, page));
    }
    public async Task<ModuleResult<long>> SubmitAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        if (!await scope.Visible(actor!).AnyAsync(t => t.Id == request.TenancyId, cancellationToken)) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(request.TenancyId, request.TargetBillId, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var context = await scope.ContextAsync(request.TenancyId, cancellationToken);
        var bill = await database.Set<Bill>().SingleOrDefaultAsync(b => b.Id == request.TargetBillId, cancellationToken);
        if (bill is null) return ModuleResult<long>.Missing();
        var check = validation.ValidateSubmission(request, new(context!, new(bill.Id, bill.TenancyId, await scope.OutstandingAsync(bill.Id, cancellationToken))), actor!);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var payment = new PaymentSubmission
        {
            TenancyId = request.TenancyId,
            TargetBillId = request.TargetBillId,
            SubmittedByUserId = actor!.UserId,
            Amount = request.Amount!.Value,
            PaymentDate = request.PaymentDate!.Value,
            Method = request.Method.ToString().ToLowerInvariant(),
            ReferenceNote = request.ReferenceNote,
            Status = "submitted",
            CreatedAt = scope.Now
        };
        database.Add(payment);
        await database.SaveChangesAsync(cancellationToken);
        database.Add(new FinancialActivity { PaymentId = payment.Id, EventType = "SubmissionCreated", ActorUserId = actor.UserId, OccurredAt = scope.Now, Amount = payment.Amount });
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(payment.Id);
    }
    public async Task<ModuleResult<long>> ReviewAsync(long id, bool confirm, string? note, Guid key, string expectedVersion, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!ActorAllowed(actor) || actor!.Role == AccountRole.Tenant) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var preview = await Visible(actor!).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (preview is null) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(preview.TenancyId, preview.TargetBillId, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!ActorAllowed(actor) || !await Visible(actor!).AnyAsync(p => p.Id == id, cancellationToken)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var operation = confirm ? "ConfirmPayment" : "RejectPayment";
        // Version is a precondition, not semantic financial input; a replay must match the original command.
        var fingerprint = FinancialCommands.Fingerprint(new { PaymentId = id, Confirm = confirm, Note = note });
        var replay = await commands.FindAsync(actor!.UserId, operation, key, cancellationToken);
        if (replay is not null)
        {
            var match = FinancialCommands.Match(replay, fingerprint);
            return match.IsValid ? ModuleResult<long>.Success(replay.ResultPaymentId!.Value) : ModuleResult<long>.Failure(match);
        }
        var payment = await database.Set<PaymentSubmission>().FromSqlInterpolated($"SELECT * FROM dbo.payment_submissions WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").SingleAsync(cancellationToken);
        var check = ModuleRules.Stale(expectedVersion, payment.RowVersion);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var context = await scope.ContextAsync(payment.TenancyId, cancellationToken);
        var bill = await database.Set<Bill>().SingleAsync(b => b.Id == payment.TargetBillId, cancellationToken);
        var review = new PaymentReviewContext(payment.Id, context!, payment.TargetBillId, payment.SubmittedByUserId, payment.Amount,
            Enum.Parse<PaymentReviewStatus>(payment.Status, true), new(bill.Id, bill.TenancyId, await scope.OutstandingAsync(bill.Id, cancellationToken)),
            await database.Set<PaymentAllocation>().AnyAsync(a => a.PaymentId == id, cancellationToken), await database.Set<Receipt>().AnyAsync(r => r.PaymentId == id, cancellationToken));
        check = confirm ? validation.ValidateConfirmation(new(id, note, key), review, actor!) : validation.ValidateRejection(new(id, note, key), review, actor!);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        payment.ReviewedAt = scope.Now;
        payment.ReviewedByUserId = actor!.UserId;
        payment.Status = confirm ? "confirmed" : "rejected";
        payment.ConfirmationNote = confirm ? note : null;
        payment.RejectionReason = confirm ? null : note;
        if (confirm)
        {
            var allocation = new PaymentAllocation { PaymentId = id, BillId = bill.Id, Amount = payment.Amount };
            database.Add(allocation);
            await database.SaveChangesAsync(cancellationToken);
            var labels = await (from t in database.Set<BashaHishab.Domain.Tenancies.Tenancy>()
                                where t.Id == payment.TenancyId
                                join u in database.Set<Unit>() on t.UnitId equals u.Id
                                join p in database.Set<Property>() on u.PropertyId equals p.Id
                                join tenant in database.Users on t.TenantId equals tenant.Id
                                join owner in database.Users on p.LandlordId equals owner.Id
                                select new { Tenant = tenant.FullName, Owner = owner.FullName, Property = p.Name, Unit = u.UnitLabel }).SingleAsync(cancellationToken);
            var descriptions = await database.Set<BillItem>().Where(i => i.BillId == bill.Id).OrderBy(i => i.Id).Select(i => i.Description).ToListAsync(cancellationToken);
            database.Add(new Receipt
            {
                PaymentId = id,
                IssuedAt = payment.ReviewedAt.Value,
                ConfirmedAmount = payment.Amount,
                Currency = "BDT",
                PaymentMethod = payment.Method,
                TenantNameSnapshot = labels.Tenant,
                LandlordNameSnapshot = labels.Owner,
                PropertyNameSnapshot = labels.Property,
                UnitLabelSnapshot = labels.Unit,
                BillDescriptionSnapshot = string.Join("; ", descriptions),
                BillingMonthSnapshot = bill.BillingMonth
            });
            database.Add(new FinancialActivity { AllocationId = allocation.Id, EventType = "AllocationCreated", ActorUserId = actor.UserId, OccurredAt = scope.Now, Amount = payment.Amount });
            database.Add(new BillActivity { BillId = bill.Id, AllocationId = allocation.Id, EventType = "PaymentAllocated", ActorUserId = actor.UserId, OccurredAt = scope.Now, Amount = payment.Amount });
        }
        database.Add(new FinancialActivity { PaymentId = id, EventType = confirm ? "SubmissionConfirmed" : "SubmissionRejected", ActorUserId = actor.UserId, OccurredAt = scope.Now, Reason = note, Amount = payment.Amount });
        database.Add(new BillActivity { BillId = bill.Id, PaymentId = id, EventType = confirm ? "PaymentConfirmed" : "PaymentRejected", ActorUserId = actor.UserId, OccurredAt = scope.Now, Reason = note, Amount = payment.Amount });
        commands.Complete(actor.UserId, operation, key, fingerprint, payment.TenancyId, bill.Id, payment: id);
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(id);
    }
    public async Task<ModuleResult<ReceiptView>> ReceiptAsync(long paymentId, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        // The Admin review exception does not confer access to ordinary tenants' financial records.
        if (!ActorAllowed(actor)) return ModuleResult<ReceiptView>.Failure(TenancyScope.Forbidden);
        var payment = await Visible(actor!).SingleOrDefaultAsync(p => p.Id == paymentId && p.Status == "confirmed", cancellationToken);
        if (payment is null) return ModuleResult<ReceiptView>.Missing();
        var receipt = await database.Set<Receipt>().AsNoTracking().SingleOrDefaultAsync(r => r.PaymentId == paymentId, cancellationToken);
        if (receipt is null) return ModuleResult<ReceiptView>.Missing();
        return ModuleResult<ReceiptView>.Success(new(receipt.ReceiptNumber, receipt.ConfirmedAmount, receipt.Currency, receipt.PaymentMethod,
            receipt.IssuedAt, receipt.TenantNameSnapshot, receipt.LandlordNameSnapshot, receipt.PropertyNameSnapshot, receipt.UnitLabelSnapshot, receipt.BillDescriptionSnapshot, receipt.BillingMonthSnapshot, payment.TenancyId, payment.TargetBillId));
    }
}
