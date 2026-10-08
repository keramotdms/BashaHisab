using System.Net;
using System.Xml.Linq;
using BashaHishab.Web.ViewModels.PublicWebsite;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace BashaHishab.IntegrationTests;

public sealed class PublicWebsiteTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public PublicWebsiteTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("about")]
    [InlineData("how-it-works")]
    [InlineData("for-tenants")]
    [InlineData("for-landlords")]
    [InlineData("help")]
    [InlineData("contact")]
    [InlineData("privacy")]
    [InlineData("terms")]
    [InlineData("cookies")]
    [InlineData("accessibility")]
    [InlineData("rental-safety")]
    public async Task InformationPagesAreAnonymousAndDoNotNeedDatabase(string slug)
    {
        using var factory = Configured(new() { ["ConnectionStrings:DefaultConnection"] = "" });
        using var client = Client(factory);
        using var response = await client.GetAsync("/" + slug);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<h1>", html);
        Assert.Contains("On this page", html);
        Assert.Contains("Privacy notice", html);
        Assert.DoesNotContain("blazor.web.js", html);
    }

    [Fact]
    public async Task HomeWithoutDatabaseHasHonestFeedFallbackAndNoInventedProperties()
    {
        using var factory = Configured(new() { ["ConnectionStrings:DefaultConnection"] = "" });
        using var client = Client(factory);
        var html = await client.GetStringAsync("/");
        Assert.Contains("Listings are temporarily unavailable.", html);
        Assert.Contains("Editorial image", html);
        Assert.DoesNotContain("class=\"rental-card\"", html);
        Assert.Contains("name=\"Location\"", html);
        Assert.Contains("name=\"MaxPrice\"", html);
    }

    [Fact]
    public async Task UnconfiguredContactDoesNotInventAddressOrAcceptSubmissions()
    {
        using var factory = Configured(new() { ["PublicWebsite:SupportEmail"] = "", ["PublicWebsite:PrivacyEmail"] = "", ["PublicWebsite:BaseUrl"] = "" });
        using var client = Client(factory);
        var html = await client.GetStringAsync("/contact");
        Assert.Contains("public support address is being finalized", html);
        Assert.DoesNotContain("mailto:", html);
        Assert.DoesNotContain("rel=\"canonical\"", html);
        using var response = await client.PostAsync("/contact", new StringContent("message=hello"));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task ConfiguredContactsAndCanonicalAreUsedWithoutTrustingRequestHost()
    {
        using var factory = Configured(new() { ["PublicWebsite:SupportEmail"] = "support@example.test", ["PublicWebsite:PrivacyEmail"] = "privacy@example.test", ["PublicWebsite:BaseUrl"] = "https://public.example.test/" });
        using var client = Client(factory);
        var html = await client.GetStringAsync("/contact");
        Assert.Contains("mailto:support@example.test", html);
        Assert.Contains("mailto:privacy@example.test", html);
        Assert.Contains("href=\"https://public.example.test/contact\"", html);
        var sitemap = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urls = sitemap.Descendants(ns + "loc").Select(node => node.Value).ToArray();
        Assert.All(urls, url => Assert.StartsWith("https://public.example.test/", url));
        Assert.DoesNotContain(urls, url => url.Contains("account") || url.Contains("admin"));
        Assert.Contains("Sitemap: https://public.example.test/sitemap.xml", await client.GetStringAsync("/robots.txt"));
    }

    [Fact]
    public async Task PrivatePagesAreNotIndexableAndUnknownPublicPagesStayNotFound()
    {
        using var client = Client(_factory);
        Assert.Contains("content=\"noindex,follow\"", await client.GetStringAsync("/account/login"));
        using var response = await client.GetAsync("/invented-public-page");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("http://example.test")]
    [InlineData("https://user:password@example.test/")]
    [InlineData("https://example.test/?redirect=other")]
    [InlineData("https://example.test/path")]
    public void UnsafeCanonicalOriginsAreIgnored(string url)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PublicWebsite:BaseUrl"] = url, ["PublicWebsite:SupportEmail"] = "not-an-email" }).Build();
        var settings = PublicWebsiteSettings.From(config);
        Assert.Null(settings.BaseUrl);
        Assert.Null(settings.SupportEmail);
    }

    private WebApplicationFactory<Program> Configured(Dictionary<string, string?> values) => _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(values)));
    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
}
