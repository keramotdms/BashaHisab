using BashaHishab.Application.Accounts;
using BashaHishab.Application.Tenancies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business)]
[Route("tenancies")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class TenanciesController(ITenancyService service) : ModuleController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default) => Show(await service.ListAsync(page, cancellationToken), "~/Views/Tenancies/Index.cshtml");
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken) => Show(await service.GetAsync(id, cancellationToken), "~/Views/Tenancies/Details.cshtml");
    [HttpGet("create/{unitId:long}"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Create(long unitId, CancellationToken cancellationToken) => Show(await service.PrepareCreationAsync(unitId, cancellationToken), "~/Views/Tenancies/Create.cshtml");
    [HttpPost("create/{unitId:long}"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Create(long unitId, string tenantId, DateOnly? startDate, decimal? agreedRent, int billingDay, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.CreateAsync(new(unitId, tenantId, startDate, agreedRent, billingDay), cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id = result.Data }) : Failure(result);
    }
    [HttpPost("{id:long}/transition"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Transition(long id, TenancyCommand request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.TransitionAsync(id, request, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id }) : Failure(result);
    }
}
