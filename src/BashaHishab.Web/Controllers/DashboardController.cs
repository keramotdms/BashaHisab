using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Web.ViewModels.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.SignedIn)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class DashboardController : Controller
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Index([FromServices] IAuthenticatedUserContext currentUser,
        [FromServices] IPropertyUnitService properties, [FromServices] IDraftListingService drafts,
        [FromServices] IListingLifecycleService listings, [FromServices] BashaHishab.Application.Reports.IReportService reports, CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        if (!AccountPermissions.Allows(actor, AccountPermissions.SignedIn)) return Forbid();
        if (AccountPermissions.Allows(actor, AccountPermissions.SystemCounts)) return Redirect("/admin/overview");
        var model = new DashboardPage(actor!);
        if (AccountPermissions.Allows(actor, AccountPermissions.Landlord))
        {
            // Sequential reads share the existing scoped EF context. Each service enforces owner scope.
            var propertyPage = await properties.ListPropertiesAsync(new(1, 5), cancellationToken);
            if (!propertyPage.Succeeded) return Forbid();
            var draftPage = await drafts.ListAsync(new(1, 5), cancellationToken);
            if (!draftPage.Succeeded) return Forbid();
            var listingPage = await listings.ListAsync(new(1, 5), cancellationToken);
            if (!listingPage.Succeeded) return Forbid();
            model = model with { Properties = propertyPage.Data, Drafts = draftPage.Data, Listings = listingPage.Data };
        }
        if (AccountPermissions.Allows(actor, AccountPermissions.Business))
        {
            var rental = await reports.OverviewAsync(cancellationToken);
            if (!rental.Succeeded) return Forbid();
            model = model with { Rental = rental.Data };
        }
        return View("~/Views/Accounts/Dashboard.cshtml", model);
    }
}
