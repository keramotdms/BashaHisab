using BashaHishab.Application.Common;
using BashaHishab.Application.Tenancies;

namespace BashaHishab.Application.Billing;

public sealed record BillSummary(long Id, long TenancyId, DateOnly Month, DateOnly DueDate, decimal Total,
    decimal Applied, decimal Outstanding, string PaymentState, string DueState, string TenancyStatus);
public sealed record BillDetails(BillSummary Bill, IReadOnlyList<BillLineRequest> Lines, IReadOnlyList<ActivityView> History);
public interface IBillingService
{
    Task<ModuleResult<ModulePage<BillSummary>>> ListAsync(int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<BillDetails>> GetAsync(long id, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> CreateAsync(BillRequest request, CancellationToken cancellationToken = default);
}
