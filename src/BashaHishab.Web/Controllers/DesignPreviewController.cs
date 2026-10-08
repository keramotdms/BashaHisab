using BashaHishab.Web.ViewModels.Design;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

// Isolated, anonymous design fixtures. No database, actor, credentials or mutation endpoints.
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DesignPreviewController : Controller
{
    [HttpGet("design")]
    public IActionResult Index() => View("~/Views/Design/Index.cshtml");

    [HttpGet("design/{space}/{page}")]
    public IActionResult Page(string space, string page)
    {
        var model = DesignCatalog.Pages.SingleOrDefault(p => p.Space == space && p.Slug == page);
        return model is null ? NotFound() : View("~/Views/Design/Page.cshtml", model);
    }
}
