using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.SystemCounts)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminOverviewController : Controller
{
    [HttpGet("admin/overview")]
    public async Task<IActionResult> Index([FromServices] ISystemOverviewService service, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(cancellationToken);
        return result.Succeeded ? View("~/Views/Administration/SystemOverview.cshtml", result.Data) : Forbid();
    }
}
