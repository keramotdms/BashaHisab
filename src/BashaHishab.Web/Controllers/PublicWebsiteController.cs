using System.Xml.Linq;
using BashaHishab.Web.ViewModels.PublicWebsite;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[AllowAnonymous]
public sealed class PublicWebsiteController(IConfiguration configuration) : Controller
{
    [HttpGet("{slug:regex(^(about|how-it-works|for-tenants|for-landlords|help|contact|privacy|terms|cookies|accessibility|rental-safety)$)}")]
    public IActionResult Page(string slug)
    {
        var page = PublicPages.Find(slug);
        return page is null ? NotFound() : View("~/Views/Home/PublicPage.cshtml", page);
    }

    [HttpGet("robots.txt")]
    public IActionResult Robots()
    {
        var settings = PublicWebsiteSettings.From(configuration);
        var sitemap = settings.BaseUrl is null ? "" : $"Sitemap: {new Uri(settings.BaseUrl, "sitemap.xml")}\n";
        string[] privatePaths = ["account", "admin", "owner", "tenant", "dashboard", "api", "error",
            "tenancies", "bills", "payments", "ledgers", "maintenance", "inquiries", "agreements", "payout-warnings"];
        return Content("User-agent: *\nAllow: /\n" + string.Join("\n", privatePaths.Select(path => $"Disallow: /{path}"))
            + "\n" + sitemap, "text/plain");
    }

    [HttpGet("sitemap.xml")]
    public IActionResult Sitemap()
    {
        var settings = PublicWebsiteSettings.From(configuration);
        if (settings.BaseUrl is null) return NotFound();
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var paths = new[] { "", "listings" }.Concat(PublicPages.All.Select(page => page.Slug));
        var document = new XDocument(new XElement(ns + "urlset", paths.Select(path =>
            new XElement(ns + "url", new XElement(ns + "loc", new Uri(settings.BaseUrl, path).AbsoluteUri)))));
        return Content(document.ToString(), "application/xml");
    }
}
