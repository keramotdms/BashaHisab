using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Maintenance;

namespace BashaHishab.Application.Maintenance;

public sealed record MaintenanceRequestInput(long TenancyId, MaintenanceCategory Category, string? Description);
public sealed record MaintenanceTransitionRequest(long RequestId, MaintenanceStatus NewStatus, string? Note);
public sealed record MaintenanceContext(long RequestId, TenancyContext Tenancy, MaintenanceStatus Status);

public interface IMaintenanceValidationService
{
    ValidationResult ValidateOpening(MaintenanceRequestInput request, TenancyContext context, BusinessActor actor);
    ValidationResult ValidateTransition(MaintenanceTransitionRequest request, MaintenanceContext context, BusinessActor actor);
}
