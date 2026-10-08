using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Landlord)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OwnerListingImagesController : Controller
{
    [HttpGet("owner/listing-images")]
    public async Task<IActionResult> Index([FromQuery] DraftPageRequest query, [FromServices] IListingImageService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListAlbumsAsync(query, cancellationToken);
        return result.Succeeded ? View("~/Views/Marketplace/OwnerImageAlbums.cshtml", result.Data) : Failure(result.Outcome);
    }
    [HttpGet("owner/listings/{listingId:long}/images")]
    public async Task<IActionResult> Manage([FromRoute] long listingId, [FromServices] IListingImageService service, CancellationToken cancellationToken)
    {
        var album = await service.GetAlbumAsync(listingId, cancellationToken);
        return album.Succeeded ? View("~/Views/Marketplace/OwnerImages.cshtml", new OwnerImageAlbumView(album.Data!)) : Failure(album.Outcome);
    }
    [HttpPost("owner/listings/{listingId:long}/images/upload")]
    [RequestSizeLimit(5242880), RequestFormLimits(MultipartBodyLengthLimit = 5242880)]
    public Task<IActionResult> Upload([FromRoute] long listingId, ListingImageUploadForm form, [FromServices] IListingImageService service, CancellationToken cancellationToken) =>
        SaveUpload(listingId, null, form, service, cancellationToken);
    [HttpPost("owner/listings/{listingId:long}/images/{imageId:long}/replace")]
    [RequestSizeLimit(5242880), RequestFormLimits(MultipartBodyLengthLimit = 5242880)]
    public Task<IActionResult> Replace([FromRoute] long listingId, [FromRoute] long imageId, ListingImageUploadForm form,
        [FromServices] IListingImageService service, CancellationToken cancellationToken) => SaveUpload(listingId, imageId, form, service, cancellationToken);
    [HttpPost("owner/listings/{listingId:long}/images/{imageId:long}/remove")]
    public async Task<IActionResult> Remove([FromRoute] long listingId, [FromRoute] long imageId, [FromServices] IListingImageService service, CancellationToken cancellationToken) =>
        await Complete(listingId, await service.RemoveAsync(listingId, imageId, cancellationToken), service, cancellationToken);
    [HttpPost("owner/listings/{listingId:long}/images/reorder")]
    public async Task<IActionResult> Reorder([FromRoute] long listingId, [FromForm] long[] imageIds, [FromServices] IListingImageService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        return await Complete(listingId, await service.ReorderAsync(listingId, imageIds, cancellationToken), service, cancellationToken);
    }
    private async Task<IActionResult> SaveUpload(long listingId, long? replacement, ListingImageUploadForm form, IListingImageService service, CancellationToken cancellationToken)
    {
        if (form.File is { Length: > 4194304 or <= 0 }) ModelState.AddModelError("File", "Image size must be 1–4,194,304 bytes.");
        if (!ModelState.IsValid) return await ErrorAlbum(listingId, service, cancellationToken, 400);
        await using var input = form.File!.OpenReadStream();
        return await Complete(listingId, await service.UploadAsync(listingId, input, form.Caption, replacement, cancellationToken), service, cancellationToken);
    }
    private async Task<IActionResult> Complete(long listingId, ImageOperationResult<long> result, IListingImageService service, CancellationToken cancellationToken)
    {
        if (result.Succeeded) return RedirectToAction(nameof(Manage), new { listingId });
        if (result.Outcome is ImageOperationOutcome.Forbidden or ImageOperationOutcome.NotFound) return Failure(result.Outcome);
        foreach (var issue in result.Validation.Issues) ModelState.AddModelError(string.Empty, issue.Message);
        return await ErrorAlbum(listingId, service, cancellationToken, result.Outcome == ImageOperationOutcome.Conflict ? 409 : 400);
    }
    private async Task<IActionResult> ErrorAlbum(long listingId, IListingImageService service, CancellationToken cancellationToken, int status)
    {
        var album = await service.GetAlbumAsync(listingId, cancellationToken);
        if (!album.Succeeded) return Failure(album.Outcome);
        Response.StatusCode = status;
        return View("~/Views/Marketplace/OwnerImages.cshtml", new OwnerImageAlbumView(album.Data!));
    }
    private IActionResult Failure(ImageOperationOutcome outcome) => outcome switch
    { ImageOperationOutcome.Forbidden => Forbid(), ImageOperationOutcome.NotFound => NotFound(), ImageOperationOutcome.Conflict => StatusCode(409), _ => BadRequest() };
}
