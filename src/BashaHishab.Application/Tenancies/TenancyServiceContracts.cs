using BashaHishab.Application.Common;

namespace BashaHishab.Application.Tenancies;

public sealed record TenancySummary(long Id, string Property, string Unit, string Status, DateOnly StartDate,
    DateOnly? EndDate, decimal Rent, byte BillingDay, string Version);
public sealed record ActivityView(string Event, DateTime At, string? Previous, string? Current, string? Reason);
public sealed record TenancyDetails(TenancySummary Tenancy, IReadOnlyList<ActivityView> History);
public sealed record TenancyCommand(string Command, string ExpectedVersion, DateOnly? EndDate);
public sealed record CreateTenancyRequest(long UnitId, string TenantId, DateOnly? StartDate, decimal? AgreedRent, int BillingDay);
public sealed record TenancyUnit(long Id, string Property, string Label);
public interface ITenancyService
{
    Task<ModuleResult<ModulePage<TenancySummary>>> ListAsync(int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<TenancyDetails>> GetAsync(long id, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> TransitionAsync(long id, TenancyCommand command, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> CreateAsync(CreateTenancyRequest request, CancellationToken cancellationToken = default);
    Task<ModuleResult<TenancyUnit>> PrepareCreationAsync(long unitId, CancellationToken cancellationToken = default);
}
