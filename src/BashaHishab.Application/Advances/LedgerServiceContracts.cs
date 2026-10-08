using BashaHishab.Application.Common;

namespace BashaHishab.Application.Advances;

public sealed record LedgerEntryView(string Ledger, string Type, decimal Amount, DateTime RecordedAt, long? BillId, string? Note);
public sealed record LedgerView(long TenancyId, decimal PrepaidBalance, decimal DepositBalance, IReadOnlyList<LedgerEntryView> Entries, string TenancyStatus, int Page, long Total);
public interface ILedgerService
{
    Task<ModuleResult<LedgerView>> GetAsync(long tenancyId, int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> PrepaidAsync(PrepaidRequest request, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> DepositAsync(DepositRequest request, CancellationToken cancellationToken = default);
}
