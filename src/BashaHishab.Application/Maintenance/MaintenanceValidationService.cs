using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Maintenance;

namespace BashaHishab.Application.Maintenance;

public sealed class MaintenanceValidationService : IMaintenanceValidationService
{
    public ValidationResult ValidateOpening(MaintenanceRequestInput request, TenancyContext context, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Tenant);
        rules.Member(actor.UserId == context.TenantId);
        rules.Active(context.Status);
        rules.Id(request.TenancyId, "TenancyId");
        rules.Require(request.TenancyId == context.TenancyId, "TenancyId", "context", "Tenancy context does not match.", ValidationIssueKind.BusinessRule);
        rules.Known(request.Category, "Category");
        rules.Text(request.Description, "Description");
        return rules.Result();
    }

    public ValidationResult ValidateTransition(MaintenanceTransitionRequest request, MaintenanceContext context, BusinessActor actor)
    {
        var rules = new Rules();
        TenancyAccess.Landlord(rules, context.Tenancy, actor);
        rules.Active(context.Tenancy.Status);
        rules.Id(request.RequestId, "RequestId");
        rules.Require(request.RequestId == context.RequestId, "RequestId", "context", "Maintenance context does not match.", ValidationIssueKind.BusinessRule);
        rules.Known(context.Status, "Status");
        rules.Known(request.NewStatus, "NewStatus");
        rules.Text(request.Note, "Note", 255, required: false);
        rules.Require((context.Status == MaintenanceStatus.Open && request.NewStatus == MaintenanceStatus.InProgress)
            || (context.Status == MaintenanceStatus.InProgress && request.NewStatus == MaintenanceStatus.Resolved),
            "NewStatus", "transition", "Use the approved Open → In Progress → Resolved lifecycle.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }
}
