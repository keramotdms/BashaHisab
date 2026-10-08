using BashaHishab.Application.Accounts;
using BashaHishab.Application.Inquiries;
using BashaHishab.Application.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business), Route("inquiries")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class InquiriesController(IInquiryService service, IPublicListingService listings) : ModuleController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default) => Show(await service.ListAsync(page, cancellationToken), "~/Views/Inquiries/Index.cshtml");
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, int page = 1, CancellationToken cancellationToken = default) => Show(await service.GetAsync(id, page, cancellationToken), "~/Views/Inquiries/Details.cshtml");
    [HttpGet("create/{listingId:long}"), Authorize(Policy = AccountPermissions.Tenant)]
    public async Task<IActionResult> Create(long listingId, CancellationToken cancellationToken)
    {
        var listing = await listings.GetAsync(listingId, cancellationToken);
        return listing.Succeeded ? View("~/Views/Inquiries/Create.cshtml", listingId) : NotFound();
    }
    [HttpPost("create/{listingId:long}"), Authorize(Policy = AccountPermissions.Tenant)]
    [EnableRateLimiting("InquiryWrites")]
    public async Task<IActionResult> Create(long listingId, string body, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.CreateAsync(listingId, body, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id = result.Data }) : Failure(result);
    }
    [HttpPost("{id:long}/post")]
    [EnableRateLimiting("InquiryWrites")]
    public async Task<IActionResult> Post(long id, string body, string expectedVersion, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.PostAsync(id, body, expectedVersion, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id }) : Failure(result);
    }
    [HttpPost("{id:long}/transition")]
    public async Task<IActionResult> Transition(long id, bool reopen, string expectedVersion, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.TransitionAsync(id, reopen, expectedVersion, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Details), new { id }) : Failure(result);
    }
}
