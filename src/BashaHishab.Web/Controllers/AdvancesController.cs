using BashaHishab.Application.Accounts;
using BashaHishab.Application.Advances;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business), Route("ledgers")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdvancesController(ILedgerService service) : ModuleController
{
    [HttpGet("{tenancyId:long}")]
    public async Task<IActionResult> Details(long tenancyId, int page = 1, CancellationToken cancellationToken = default) => Show(await service.GetAsync(tenancyId, page, cancellationToken), "~/Views/Advances/Details.cshtml");
    [HttpPost("{tenancyId:long}/prepaid"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Prepaid(long tenancyId, PrepaidRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || request.TenancyId != tenancyId) return InvalidForm();
        var result = await service.PrepaidAsync(request, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { tenancyId }) : Failure(result);
    }
    [HttpPost("{tenancyId:long}/deposit"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Deposit(long tenancyId, DepositRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || request.TenancyId != tenancyId) return InvalidForm();
        var result = await service.DepositAsync(request, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { tenancyId }) : Failure(result);
    }
}
