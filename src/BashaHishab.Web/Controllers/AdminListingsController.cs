using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Application.Marketplace;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.ListingModeration)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminListingsController : Controller
{
    [HttpGet("admin/listings")]
    public async Task<IActionResult> Index([FromQuery] DraftPageRequest query, [FromServices] IListingModerationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListAsync(query, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/AdminListings.cshtml", result.Data) : Failure(result.Outcome);
    }
    [HttpGet("admin/listings/{listingId:long}")]
    public async Task<IActionResult> Details([FromRoute] long listingId, [FromServices] IListingModerationService service, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(listingId, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/AdminListingDetails.cshtml", result.Data) : Failure(result.Outcome);
    }
    [HttpGet("admin/listings/{listingId:long}/history")]
    public async Task<IActionResult> History([FromRoute] long listingId, [FromQuery] DraftPageRequest query, [FromServices] IListingModerationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.HistoryAsync(listingId, query, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/AdminListingHistory.cshtml", result.Data) : Failure(result.Outcome);
    }
    [HttpPost("admin/listings/{listingId:long}/hide")]
    public async Task<IActionResult> Hide([FromRoute] long listingId, ListingModerationForm form, [FromServices] IListingModerationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        return Complete(listingId, await service.HideAsync(listingId, new(form.ExpectedVersion, form.Reason), cancellationToken));
    }
    [HttpPost("admin/listings/{listingId:long}/restore")]
    public async Task<IActionResult> Restore([FromRoute] long listingId, ListingModerationForm form, [FromServices] IListingModerationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        return Complete(listingId, await service.RestoreAsync(listingId, new(form.ExpectedVersion, form.Reason), cancellationToken));
    }
    private IActionResult InvalidForm()
    {
        Response.StatusCode = 400;
        return View("~/Views/Marketplace/ListingModerationFailure.cshtml", new BashaHishab.Application.Common.ValidationResult([
            new("Form", "input", "Provide a valid review version and a nonblank reason of at most 500 characters.", BashaHishab.Application.Common.ValidationIssueKind.Input)]));
    }
    private IActionResult Complete(long listingId, ListingModerationResult<ListingModerated> result)
    {
        if (result.Succeeded)
        {
            TempData["ModerationMessage"] = $"Listing {listingId} is now {result.Data!.NewStatus}.";
            return RedirectToAction(nameof(Details), new { listingId });
        }
        if (result.Outcome is ListingModerationOutcome.Forbidden or ListingModerationOutcome.NotFound) return Failure(result.Outcome);
        Response.StatusCode = result.Outcome == ListingModerationOutcome.Conflict ? 409 : 400;
        return View("~/Views/Marketplace/ListingModerationFailure.cshtml", result.Validation);
    }
    private IActionResult Failure(ListingModerationOutcome outcome) => outcome switch
    { ListingModerationOutcome.Forbidden => Forbid(), ListingModerationOutcome.NotFound => NotFound(), ListingModerationOutcome.Conflict => StatusCode(409), _ => BadRequest() };
}
