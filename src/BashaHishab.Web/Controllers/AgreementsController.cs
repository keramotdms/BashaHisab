using BashaHishab.Application.Accounts;
using BashaHishab.Application.Tenancies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business), Route("agreements")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AgreementsController(IAgreementService service) : ModuleController
{
    [HttpGet("tenancy/{tenancyId:long}")]
    public async Task<IActionResult> Index(long tenancyId, CancellationToken cancellationToken) => Show(await service.ListAsync(tenancyId, cancellationToken), "~/Views/Tenancies/Agreements.cshtml");
    [HttpPost("create")]
    public async Task<IActionResult> Create(DueDateAgreementRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.CreateAsync(request, cancellationToken);
        return result.Succeeded ? Redirect("/bills/" + request.BillId) : Failure(result);
    }
    [HttpPost("{id:long}/accept")]
    public async Task<IActionResult> Accept(long id, string expectedVersion, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.AcceptAsync(id, expectedVersion, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Index), new { tenancyId = result.Data }) : Failure(result);
    }
}
