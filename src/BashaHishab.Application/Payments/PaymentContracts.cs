using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Payments;

namespace BashaHishab.Application.Payments;

public sealed record PaymentRequest(long TenancyId, long TargetBillId, decimal? Amount,
    DateOnly? PaymentDate, PaymentMethod Method, string? ReferenceNote);
public sealed record BillTargetContext(long BillId, long TenancyId, decimal Outstanding);
public sealed record PaymentSubmissionContext(TenancyContext Tenancy, BillTargetContext Bill);
// No target-bill or amount override on review commands.
public sealed record ConfirmPaymentRequest(long PaymentId, string? ConfirmationNote, Guid IdempotencyKey);
public sealed record RejectPaymentRequest(long PaymentId, string? RejectionReason, Guid IdempotencyKey);
public sealed record PaymentReviewContext(long PaymentId, TenancyContext Tenancy, long TargetBillId,
    string SubmittedByUserId, decimal Amount, PaymentReviewStatus Status, BillTargetContext Bill,
    bool HasAllocation, bool HasReceipt);

public interface IPaymentValidationService
{
    ValidationResult ValidateSubmission(PaymentRequest request, PaymentSubmissionContext context, BusinessActor actor);
    ValidationResult ValidateConfirmation(ConfirmPaymentRequest request, PaymentReviewContext context, BusinessActor actor);
    ValidationResult ValidateRejection(RejectPaymentRequest request, PaymentReviewContext context, BusinessActor actor);
}
