using BashaHishab.Application.Common;
using BashaHishab.Application.Tenancies;

namespace BashaHishab.Application.Maintenance;

public sealed record MaintenanceView(long Id, long TenancyId, string Category, string Description, string Status, DateTime CreatedAt, string Version);
public sealed record MaintenanceDetails(MaintenanceView Request, IReadOnlyList<ActivityView> History, string TenancyStatus);
public interface IMaintenanceService
{
    Task<ModuleResult<ModulePage<MaintenanceView>>> ListAsync(int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<MaintenanceDetails>> GetAsync(long id, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> OpenAsync(MaintenanceRequestInput request, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> TransitionAsync(MaintenanceTransitionRequest request, string version, CancellationToken cancellationToken = default);
}
