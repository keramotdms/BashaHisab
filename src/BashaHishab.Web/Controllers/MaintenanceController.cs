using BashaHishab.Application.Accounts;
using BashaHishab.Application.Maintenance;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Maintenance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business), Route("maintenance")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class MaintenanceController(IMaintenanceService service, ITenancyService tenancies) : ModuleController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default) => Show(await service.ListAsync(page, cancellationToken), "~/Views/Maintenance/Index.cshtml");
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken) => Show(await service.GetAsync(id, cancellationToken), "~/Views/Maintenance/Details.cshtml");
    [HttpGet("open/{tenancyId:long}"), Authorize(Policy = AccountPermissions.Tenant)]
    public async Task<IActionResult> Open(long tenancyId, CancellationToken cancellationToken)
    {
        var result = await tenancies.GetAsync(tenancyId, cancellationToken);
        if (result.Succeeded && result.Data!.Tenancy.Status != "Active") return RedirectToAction("Details", "Tenancies", new { id = tenancyId });
        return Show(result, "~/Views/Maintenance/Open.cshtml");
    }
    [HttpPost("open/{tenancyId:long}"), Authorize(Policy = AccountPermissions.Tenant)]
    public async Task<IActionResult> Open(long tenancyId, MaintenanceCategory category, string description, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.OpenAsync(new(tenancyId, category, description), cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id = result.Data }) : Failure(result);
    }
    [HttpPost("{id:long}/transition"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Transition(long id, MaintenanceStatus newStatus, string? note, string expectedVersion, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.TransitionAsync(new(id, newStatus, note), expectedVersion, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id }) : Failure(result);
    }
}
