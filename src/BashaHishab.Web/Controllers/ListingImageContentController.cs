using BashaHishab.Application.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ListingImageContentController : Controller
{
    [HttpGet("listing-images/{imageId:long}")]
    public async Task<IActionResult> Image([FromRoute] long imageId, CancellationToken cancellationToken)
    {
        if (imageId <= 0) return NotFound();
        var result = await HttpContext.RequestServices.GetRequiredService<IListingImageService>().OpenPublicAsync(imageId, cancellationToken);
        if (result is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(result.Content, result.ContentType);
    }
}
