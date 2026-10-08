using BashaHishab.Application.Accounts;
using BashaHishab.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ReportsController(IReportService service) : ModuleController
{
    [HttpGet("owner/collections"), Authorize(Policy = AccountPermissions.Landlord)]
    public async Task<IActionResult> Collections(DateOnly? month, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var today = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka"));
        return Show(await service.CollectionsAsync(month ?? new DateOnly(today.Year, today.Month, 1), cancellationToken), "~/Views/Reports/Collections.cshtml");
    }
    [HttpGet("payout-warnings")]
    public async Task<IActionResult> Warnings(int page = 1, CancellationToken cancellationToken = default) => Show(await service.WarningsAsync(page, cancellationToken), "~/Views/Reports/Warnings.cshtml");
}
