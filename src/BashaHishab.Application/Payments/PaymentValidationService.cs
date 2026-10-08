using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Payments;

namespace BashaHishab.Application.Payments;

public sealed class PaymentValidationService : IPaymentValidationService
{
    public ValidationResult ValidateSubmission(PaymentRequest request, PaymentSubmissionContext context, BusinessActor actor)
    {
        var rules = new Rules();
        TenancyAccess.Party(rules, context.Tenancy, actor);
        rules.Active(context.Tenancy.Status);
        rules.Id(request.TenancyId, "TenancyId");
        rules.Id(request.TargetBillId, "TargetBillId");
        rules.Require(request.TenancyId == context.Tenancy.TenancyId && request.TargetBillId == context.Bill.BillId
            && context.Bill.TenancyId == context.Tenancy.TenancyId, "TargetBillId", "context", "The selected bill must belong to this tenancy.", ValidationIssueKind.BusinessRule);
        rules.Money(request.Amount, "Amount");
        rules.Date(request.PaymentDate, "PaymentDate");
        rules.Known(request.Method, "Method");
        rules.Text(request.ReferenceNote, "ReferenceNote", 120, required: false);
        // No balance reduction, receipt, or confirmation-time excess check at submission.
        return rules.Result();
    }

    public ValidationResult ValidateConfirmation(ConfirmPaymentRequest request, PaymentReviewContext context, BusinessActor actor)
    {
        var rules = Review(request.PaymentId, request.IdempotencyKey, context, actor);
        rules.Text(request.ConfirmationNote, "ConfirmationNote", 500);
        rules.Money(context.Amount, "Amount");
        rules.Money(context.Bill.Outstanding, "Outstanding", positive: false, storedAmount: false);
        rules.Require(context.Amount <= context.Bill.Outstanding, "Amount", "excess", "Confirmation cannot exceed current outstanding.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    public ValidationResult ValidateRejection(RejectPaymentRequest request, PaymentReviewContext context, BusinessActor actor)
    {
        var rules = Review(request.PaymentId, request.IdempotencyKey, context, actor);
        rules.Text(request.RejectionReason, "RejectionReason", 255);
        return rules.Result();
    }

    private static Rules Review(long paymentId, Guid key, PaymentReviewContext context, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Landlord, AccountRole.Admin);
        rules.Active(context.Tenancy.Status);
        rules.Id(paymentId, "PaymentId");
        rules.Id(context.TargetBillId, "TargetBillId");
        rules.Require(context.TargetBillId == context.Bill.BillId && context.Bill.TenancyId == context.Tenancy.TenancyId,
            "TargetBillId", "context", "The stored target must match the authoritative same-tenancy bill.", ValidationIssueKind.BusinessRule);
        rules.Require(paymentId == context.PaymentId, "PaymentId", "context", "Payment context does not match.", ValidationIssueKind.BusinessRule);
        rules.Require(key != Guid.Empty, "IdempotencyKey", "key", "A nonempty UUID command key is required.");
        rules.Require(context.Status == PaymentReviewStatus.Submitted && !context.HasAllocation && !context.HasReceipt,
            "Status", "reviewed", "Only an unreviewed submission without financial effects is eligible.", ValidationIssueKind.BusinessRule);
        rules.Require(actor.UserId != context.SubmittedByUserId, "Actor", "selfReview", "A submitter cannot review their own claim.", ValidationIssueKind.Forbidden);
        var tenantSubmitted = context.SubmittedByUserId == context.Tenancy.TenantId;
        var landlordSubmitted = context.SubmittedByUserId == context.Tenancy.LandlordId;
        rules.Member((tenantSubmitted && actor.Role == AccountRole.Landlord && actor.UserId == context.Tenancy.LandlordId)
            || (landlordSubmitted && actor.Role == AccountRole.Admin));
        return rules;
    }
}
