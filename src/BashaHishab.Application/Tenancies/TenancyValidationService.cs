using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Tenancies;

namespace BashaHishab.Application.Tenancies;

public sealed class TenancyValidationService : ITenancyValidationService
{
    public TenancyTransitionResponse ValidateActivation(long tenancyId, TenancyLifecycleContext context, BusinessActor actor, DateOnly businessDate)
    {
        var rules = Landlord(tenancyId, context, actor);
        rules.Require(context.Tenancy.Status == TenancyStatus.Pending, "Status", "pending", "Only a Pending tenancy can be activated.", ValidationIssueKind.BusinessRule);
        rules.Require(context.StartDate <= businessDate, "StartDate", "future", "Activation cannot precede the effective start date.", ValidationIssueKind.BusinessRule);
        rules.Require(!context.HasOtherActiveTenancy, "UnitId", "occupied", "The unit already has an Active tenancy.", ValidationIssueKind.BusinessRule);
        return Transition(rules, TenancyStatus.Active);
    }

    public TenancyTransitionResponse ValidatePendingCancellation(long tenancyId, TenancyLifecycleContext context, BusinessActor actor)
    {
        var rules = Landlord(tenancyId, context, actor);
        rules.Require(context.Tenancy.Status == TenancyStatus.Pending, "Status", "pending", "Only a Pending tenancy uses this cancellation command.", ValidationIssueKind.BusinessRule);
        return Transition(rules, TenancyStatus.Closed);
    }

    public TenancyTransitionResponse ValidateClosure(CloseTenancyRequest request, TenancyLifecycleContext context, BusinessActor actor)
    {
        var rules = Landlord(request.TenancyId, context, actor);
        rules.Require(context.Tenancy.Status == TenancyStatus.Active, "Status", "active", "Ordinary move-out closure requires an Active tenancy.", ValidationIssueKind.BusinessRule);
        rules.Date(request.EndDate, "EndDate");
        rules.Require(request.EndDate is null || request.EndDate >= context.StartDate, "EndDate", "date", "End date cannot precede start date.");
        // Closure does not inspect, clear, forgive or settle financial balances.
        return Transition(rules, TenancyStatus.Closed);
    }

    public TenancyTransitionResponse ValidateReopening(ReopenTenancyRequest request, TenancyLifecycleContext context,
        ReopeningAgreement agreement, BusinessActor actor, DateOnly businessDate)
    {
        var rules = new Rules();
        // Latest confirmed Closed-tenancy policy permits refunds only, not reopening.
        rules.Require(false, "Status", "closedReadOnly", "Closed tenancies permit refunds only; reopening is not available.", ValidationIssueKind.BusinessRule);
        var formerRoleMismatch = (actor.UserId == context.Tenancy.LandlordId && actor.Role == AccountRole.Tenant)
            || (actor.UserId == context.Tenancy.TenantId && actor.Role == AccountRole.Landlord);
        if (formerRoleMismatch)
        {
            rules.Actor(actor, AccountRole.Landlord, AccountRole.Tenant);
            rules.Require(false, "Actor", "currentRole", "The current role does not authorize this participant action.", ValidationIssueKind.Forbidden);
        }
        else
        {
            TenancyAccess.Party(rules, context.Tenancy, actor);
        }
        rules.Id(request.TenancyId, "TenancyId");
        rules.Id(request.AgreementId, "AgreementId");
        rules.Require(request.TenancyId == context.Tenancy.TenancyId && request.AgreementId == agreement.AgreementId
            && agreement.TenancyId == context.Tenancy.TenancyId, "AgreementId", "context", "Agreement context does not match.", ValidationIssueKind.BusinessRule);
        rules.Text(agreement.Text, "AgreementText", 2000);
        rules.Require(context.Tenancy.Status == TenancyStatus.Closed && agreement.ExpectedStatus == TenancyStatus.Closed
            && !agreement.AlreadyApplied, "Status", "stale", "An unapplied agreement for the current Closed tenancy is required.", ValidationIssueKind.BusinessRule);
        rules.Require(agreement.TenantId == context.Tenancy.TenantId && agreement.LandlordId == context.Tenancy.LandlordId
            && agreement.TenantAccepted && agreement.LandlordAccepted, "AgreementId", "acceptance",
            "Both current parties must separately accept the same agreement.", ValidationIssueKind.BusinessRule);
        var target = context.StartDate > businessDate ? TenancyStatus.Pending : TenancyStatus.Active;
        rules.Require(target != TenancyStatus.Pending || context.WasCancelledWhilePending, "Status", "history",
            "Future-start reopening requires a recorded Pending cancellation.", ValidationIssueKind.BusinessRule);
        if (target == TenancyStatus.Active)
            rules.Require(!context.HasOtherActiveTenancy, "UnitId", "occupied", "The unit already has an Active tenancy.", ValidationIssueKind.BusinessRule);
        return Transition(rules, target);
    }

    private static Rules Landlord(long id, TenancyLifecycleContext context, BusinessActor actor)
    {
        var rules = new Rules();
        TenancyAccess.Landlord(rules, context.Tenancy, actor);
        rules.Id(id, "TenancyId");
        rules.Known(context.Tenancy.Status, "Status");
        rules.Require(id == context.Tenancy.TenancyId, "TenancyId", "context", "Tenancy context does not match.", ValidationIssueKind.BusinessRule);
        return rules;
    }

    private static TenancyTransitionResponse Transition(Rules rules, TenancyStatus status)
    {
        var validation = rules.Result();
        return new(validation, validation.IsValid ? status : null);
    }
}
