using BashaHishab.Application.Accounts;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Tenancies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business), Route("bills")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class BillingController(IBillingService service, ITenancyService tenancies) : ModuleController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default) => Show(await service.ListAsync(page, cancellationToken), "~/Views/Billing/Index.cshtml");
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken) => Show(await service.GetAsync(id, cancellationToken), "~/Views/Billing/Details.cshtml");
    [HttpGet("create/{tenancyId:long}"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Create(long tenancyId, CancellationToken cancellationToken)
    {
        var result = await tenancies.GetAsync(tenancyId, cancellationToken);
        if (result.Succeeded && result.Data!.Tenancy.Status != "Active") return RedirectToAction("Details", "Tenancies", new { id = tenancyId });
        return Show(result, "~/Views/Billing/Create.cshtml");
    }
    [HttpPost("create/{tenancyId:long}"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Create(long tenancyId, DateOnly? billingMonth, DateOnly? dueDate, List<BillLineRequest?>? lines, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var supplied = lines?.Where(l => l is null || l.Type == BashaHishab.Domain.Billing.ChargeType.Rent || l.Amount.HasValue || !string.IsNullOrWhiteSpace(l.Description)).ToList();
        var result = await service.CreateAsync(new(tenancyId, billingMonth, dueDate, supplied), cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id = result.Data }) : Failure(result);
    }
}
