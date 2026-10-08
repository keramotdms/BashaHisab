using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Tenancies;

namespace BashaHishab.Application.Tenancies;

public sealed record TenancyLifecycleContext(TenancyContext Tenancy, DateOnly StartDate,
    bool HasOtherActiveTenancy, bool WasCancelledWhilePending);
public sealed record CloseTenancyRequest(long TenancyId, DateOnly? EndDate);
public sealed record ReopenTenancyRequest(long TenancyId, long AgreementId);
public sealed record ReopeningAgreement(long AgreementId, long TenancyId, string? Text,
    string TenantId, string LandlordId, bool TenantAccepted, bool LandlordAccepted,
    TenancyStatus ExpectedStatus, bool AlreadyApplied);
public sealed record TenancyTransitionResponse(ValidationResult Validation, TenancyStatus? TargetStatus);

public interface ITenancyValidationService
{
    TenancyTransitionResponse ValidateActivation(long tenancyId, TenancyLifecycleContext context, BusinessActor actor, DateOnly businessDate);
    TenancyTransitionResponse ValidatePendingCancellation(long tenancyId, TenancyLifecycleContext context, BusinessActor actor);
    TenancyTransitionResponse ValidateClosure(CloseTenancyRequest request, TenancyLifecycleContext context, BusinessActor actor);
    TenancyTransitionResponse ValidateReopening(ReopenTenancyRequest request, TenancyLifecycleContext context,
        ReopeningAgreement agreement, BusinessActor actor, DateOnly businessDate);
}
