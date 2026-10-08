using BashaHishab.Application.Common;
using BashaHishab.Application.Payments;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;

namespace BashaHishab.Application.Advances;

public sealed record PrepaidRequest(long TenancyId, PrepaidEntryType Type, decimal? Amount,
    long? BillId, string? Note, Guid IdempotencyKey);
public sealed record DepositRequest(long TenancyId, DepositEntryType Type, decimal? Amount,
    string? Note, Guid IdempotencyKey);
public sealed record LedgerContext(TenancyContext Tenancy, decimal PrepaidBalance, decimal DepositBalance, BillTargetContext? Bill);

public interface ILedgerValidationService
{
    ValidationResult ValidatePrepaid(PrepaidRequest request, LedgerContext context, BusinessActor actor);
    ValidationResult ValidateDeposit(DepositRequest request, LedgerContext context, BusinessActor actor);
}
