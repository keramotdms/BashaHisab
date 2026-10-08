using System.Net;
using System.Text.RegularExpressions;
using BashaHishab.Web.ViewModels.Design;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BashaHishab.IntegrationTests;

public sealed class DesignPreviewTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public DesignPreviewTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task AllPreviewScreensRenderAnonymouslyWithOnlyPreviewNavigation()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        var routes = DesignCatalog.Pages.Select(page => page.Url).Append("/design").ToHashSet(StringComparer.Ordinal);
        Assert.Equal(DesignCatalog.Pages.Count + 1, routes.Count);
        foreach (var route in routes)
        {
            using var response = await client.GetAsync(route);
            var html = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{route}: {response.StatusCode}");
            Assert.Contains("noindex,nofollow", html);
            Assert.Contains("fictional", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("method=\"post\"", html, StringComparison.OrdinalIgnoreCase);
            foreach (Match match in Regex.Matches(html, "href=\"([^\"]+)\"", RegexOptions.CultureInvariant))
            {
                var link = WebUtility.HtmlDecode(match.Groups[1].Value);
                Assert.True(link.StartsWith('#') || link.EndsWith(".css", StringComparison.Ordinal) || link.EndsWith(".png", StringComparison.Ordinal) || routes.Contains(link), $"{route} has unexpected link {link}");
            }
        }
    }

    [Fact]
    public async Task UnknownPreviewScreenIsNotFound()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync("/design/admin/unknown");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
