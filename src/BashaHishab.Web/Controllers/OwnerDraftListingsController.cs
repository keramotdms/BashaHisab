using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Route("owner/listings/drafts")]
[Authorize(Policy = AccountPermissions.Landlord)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OwnerDraftListingsController : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] DraftPageRequest query, [FromServices] IDraftListingService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListAsync(query, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/Drafts.cshtml", result.Data) : Failure(result.Outcome);
    }

    [HttpGet("{listingId:long}")]
    public async Task<IActionResult> Details([FromRoute] long listingId, [FromServices] IDraftListingService service, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(listingId, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/DraftDetails.cshtml", result.Data) : Failure(result.Outcome);
    }

    [HttpGet("create/{unitId:long}")]
    public Task<IActionResult> Create([FromRoute] long unitId, [FromServices] IDraftListingService service, CancellationToken cancellationToken) =>
        CreateForm(unitId, new(), service, cancellationToken);

    [HttpPost("create/{unitId:long}")]
    public async Task<IActionResult> Create([FromRoute] long unitId, DraftListingForm form, [FromServices] IDraftListingService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { Response.StatusCode = 400; return await CreateForm(unitId, form, service, cancellationToken); }
        var result = await service.CreateAsync(form.Creation(unitId), cancellationToken);
        if (result.Succeeded) return RedirectToAction(nameof(Details), new { listingId = result.Data!.ListingId });
        if (result.Outcome is DraftOutcome.Forbidden or DraftOutcome.NotFound) return Failure(result.Outcome);
        AddErrors(result.Validation);
        Response.StatusCode = result.Outcome == DraftOutcome.Conflict ? 409 : 400;
        return await CreateForm(unitId, form, service, cancellationToken);
    }

    [HttpGet("{listingId:long}/edit")]
    public async Task<IActionResult> Edit([FromRoute] long listingId, [FromServices] IDraftListingService service, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(listingId, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/EditDraft.cshtml", new DraftFormPage(result.Data!.Unit,
            DraftListingForm.From(result.Data), listingId)) : Failure(result.Outcome);
    }

    [HttpPost("{listingId:long}/edit")]
    public async Task<IActionResult> Edit([FromRoute] long listingId, DraftListingForm form, [FromServices] IDraftListingService service, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await service.UpdateAsync(listingId, form.Update(), cancellationToken);
            if (result.Succeeded) return RedirectToAction(nameof(Details), new { listingId = result.Data!.ListingId });
            if (result.Outcome is DraftOutcome.Forbidden or DraftOutcome.NotFound) return Failure(result.Outcome);
            AddErrors(result.Validation);
            Response.StatusCode = result.Outcome == DraftOutcome.Conflict ? 409 : 400;
        }
        else Response.StatusCode = 400;
        var current = await service.GetAsync(listingId, cancellationToken);
        return current.Succeeded ? View("~/Views/Marketplace/EditDraft.cshtml", new DraftFormPage(current.Data!.Unit, form, listingId)) : Failure(current.Outcome);
    }

    private async Task<IActionResult> CreateForm(long unitId, DraftListingForm form, IDraftListingService service, CancellationToken cancellationToken)
    {
        var unit = await service.GetUnitAsync(unitId, cancellationToken);
        if (!unit.Succeeded) return Failure(unit.Outcome);
        if (unit.Data!.IsOccupied) return Conflict("Create a Draft only for a vacant unit.");
        return View("~/Views/Marketplace/CreateDraft.cshtml", new DraftFormPage(unit.Data, form));
    }

    private void AddErrors(BashaHishab.Application.Common.ValidationResult validation)
    {
        foreach (var issue in validation.Issues) ModelState.AddModelError(string.Empty, issue.Message);
    }
    private IActionResult Failure(DraftOutcome outcome) => outcome switch
    {
        DraftOutcome.Forbidden => Forbid(),
        DraftOutcome.NotFound => NotFound(),
        DraftOutcome.Conflict => StatusCode(409),
        _ => BadRequest()
    };
}
