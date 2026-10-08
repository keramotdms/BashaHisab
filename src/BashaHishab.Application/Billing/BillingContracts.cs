using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Billing;

namespace BashaHishab.Application.Billing;

public sealed record BillLineRequest(ChargeType Type, string? Description, decimal? Amount);
public sealed record BillRequest(long TenancyId, DateOnly? BillingMonth, DateOnly? DueDate, IReadOnlyList<BillLineRequest?>? Lines);
public sealed record BillingContext(TenancyContext Tenancy, bool MonthlyBillAlreadyExists);
public sealed record BillBalanceRequest(decimal Total, decimal Applied, DateOnly DueDate, DateOnly BusinessDate);
public sealed record BillBalanceResponse(ValidationResult Validation, decimal? Outstanding,
    BillPaymentState? PaymentState, BillDueState? DueState);

public interface IBillingValidationService
{
    ValidationResult ValidateBill(BillRequest request, BillingContext context, BusinessActor actor);
    BillBalanceResponse CalculateBalance(BillBalanceRequest request);
}
