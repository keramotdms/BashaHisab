using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Route("owner/listings/{listingId:long}/publish")]
[Authorize(Policy = AccountPermissions.Landlord)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OwnerListingPublicationController : Controller
{
    [HttpPost]
    public async Task<IActionResult> Publish([FromRoute] long listingId, ListingPublicationForm form,
        [FromServices] IListingPublicationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest("A valid review version is required.");
        var result = await service.PublishAsync(listingId, new(form.ExpectedVersion), cancellationToken);
        if (result.Succeeded)
        {
            TempData["PublicationMessage"] = $"Listing {result.Data!.ListingId} was published. Public visibility follows availability and vacancy rules.";
            return RedirectToAction("Index", "OwnerDraftListings");
        }
        if (result.Outcome == PublicationOutcome.Forbidden) return Forbid();
        if (result.Outcome == PublicationOutcome.NotFound) return NotFound();
        Response.StatusCode = result.Outcome == PublicationOutcome.Conflict ? 409 : 400;
        return View("~/Views/Marketplace/PublicationFailure.cshtml", result.Validation);
    }
}
