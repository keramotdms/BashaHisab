using BashaHishab.Application.Marketplace;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Route("listings")]
[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class PublicListingsController : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] PublicListingQuery query, CancellationToken cancellationToken)
    {
        var check = PublicListingRules.Validate(query);
        foreach (var issue in check.Issues) ModelState.AddModelError(issue.Field, issue.Message);
        if (!ModelState.IsValid)
        {
            Response.StatusCode = 400;
            return View("~/Views/Marketplace/PublicBrowse.cshtml", new PublicListingBrowse(query, null));
        }
        // Invalid input can render without resolving a database-backed service.
        var result = await HttpContext.RequestServices.GetRequiredService<IPublicListingService>().BrowseAsync(query, cancellationToken);
        if (!result.Succeeded) return BadRequest();
        return View("~/Views/Marketplace/PublicBrowse.cshtml", new PublicListingBrowse(result.Data!.Query, result.Data));
    }

    [HttpGet("{listingId:long}")]
    public async Task<IActionResult> Details([FromRoute] long listingId, CancellationToken cancellationToken)
    {
        if (listingId <= 0 || !ModelState.IsValid) return NotFound();
        var result = await HttpContext.RequestServices.GetRequiredService<IPublicListingService>().GetAsync(listingId, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/PublicDetails.cshtml", result.Data) : NotFound();
    }
}
