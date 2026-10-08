using BashaHishab.Application.Common;

namespace BashaHishab.Application.Payments;

public sealed record PaymentView(long Id, long TenancyId, long BillId, decimal Amount, DateOnly PaymentDate,
    string Method, string Status, bool CanReview, string? ConfirmationNote, string? RejectionReason, DateTime? ReviewedAt, string Version);
public sealed record ReceiptView(string Number, decimal Amount, string Currency, string Method, DateTime IssuedAt,
    string Tenant, string Landlord, string Property, string Unit, string Description, DateOnly Month, long TenancyId, long BillId);
public interface IPaymentService
{
    Task<ModuleResult<ModulePage<PaymentView>>> ListAsync(int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> SubmitAsync(PaymentRequest request, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> ReviewAsync(long id, bool confirm, string? note, Guid key, string expectedVersion, CancellationToken cancellationToken = default);
    Task<ModuleResult<ReceiptView>> ReceiptAsync(long paymentId, CancellationToken cancellationToken = default);
}
