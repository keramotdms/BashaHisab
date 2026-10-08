using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Landlord)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OwnerListingLifecycleController : Controller
{
    [HttpGet("owner/listings")]
    public async Task<IActionResult> Index([FromQuery] DraftPageRequest query, [FromServices] IListingLifecycleService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListAsync(query, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/OwnerListingStates.cshtml", result.Data) : Failure(result.Outcome);
    }
    [HttpGet("owner/listings/{listingId:long}/lifecycle")]
    public async Task<IActionResult> Details([FromRoute] long listingId, [FromServices] IListingLifecycleService service, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(listingId, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/OwnerListingLifecycle.cshtml", result.Data) : Failure(result.Outcome);
    }
    [HttpPost("owner/listings/{listingId:long}/pause")]
    public async Task<IActionResult> Pause([FromRoute] long listingId, ListingPublicationForm form, [FromServices] IListingLifecycleService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest("A valid review version is required.");
        return Complete(listingId, await service.PauseAsync(listingId, new(form.ExpectedVersion), cancellationToken));
    }
    [HttpPost("owner/listings/{listingId:long}/close")]
    public async Task<IActionResult> Close([FromRoute] long listingId, ListingPublicationForm form, [FromServices] IListingLifecycleService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest("A valid review version is required.");
        return Complete(listingId, await service.CloseAsync(listingId, new(form.ExpectedVersion), cancellationToken));
    }
    private IActionResult Complete(long listingId, ListingLifecycleResult<ListingTransition> result)
    {
        if (result.Succeeded)
        {
            TempData["LifecycleMessage"] = $"Listing {listingId} is now {result.Data!.NewStatus}.";
            return RedirectToAction(nameof(Details), new { listingId });
        }
        if (result.Outcome is ListingLifecycleOutcome.Forbidden or ListingLifecycleOutcome.NotFound) return Failure(result.Outcome);
        Response.StatusCode = result.Outcome == ListingLifecycleOutcome.Conflict ? 409 : 400;
        return View("~/Views/Marketplace/ListingLifecycleFailure.cshtml", result.Validation);
    }
    private IActionResult Failure(ListingLifecycleOutcome outcome) => outcome switch
    { ListingLifecycleOutcome.Forbidden => Forbid(), ListingLifecycleOutcome.NotFound => NotFound(), ListingLifecycleOutcome.Conflict => StatusCode(409), _ => BadRequest() };
}
