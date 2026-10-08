using BashaHishab.Application.Common;

namespace BashaHishab.Application.Tenancies;

public sealed record DueDateAgreementRequest(long BillId, DateOnly? ProposedDueDate, string Text);
public sealed record AgreementView(long Id, long TenancyId, long BillId, string Text, DateOnly? PreviousDate, DateOnly? ProposedDate,
    bool TenantAccepted, bool LandlordAccepted, bool Applied, string Version, bool CanAccept);
public interface IAgreementService
{
    Task<ModuleResult<IReadOnlyList<AgreementView>>> ListAsync(long tenancyId, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> CreateAsync(DueDateAgreementRequest request, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> AcceptAsync(long id, string version, CancellationToken cancellationToken = default);
}
