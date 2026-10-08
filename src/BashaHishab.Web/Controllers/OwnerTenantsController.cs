using BashaHishab.Application.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Landlord), Route("owner/tenants")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OwnerTenantsController(ITenantOnboardingService service) : ModuleController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? query, int page = 1, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid) return InvalidForm();
        return Show(await service.SearchAsync(query, page, cancellationToken), "~/Views/Tenancies/TenantSearch.cshtml");
    }
    [HttpGet("create")]
    public IActionResult Create() => View("~/Views/Tenancies/CreateTenant.cshtml");
    [HttpPost("create")]
    public async Task<IActionResult> Create(CreateTenantRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        return Show(await service.CreateAsync(request, cancellationToken), "~/Views/Tenancies/TenantCreated.cshtml");
    }
    [HttpPost("{id}/send-invitation")]
    public async Task<IActionResult> Send(string id, CancellationToken cancellationToken) => Show(await service.SendInvitationAsync(id, cancellationToken), "~/Views/Tenancies/InvitationStatus.cshtml");
}
