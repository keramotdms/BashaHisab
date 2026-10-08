using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BashaHishab.IntegrationTests;

public sealed class FoundationHostTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FoundationHostTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task MainPageRendersPublicHomepageWithoutRequiringLogin()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("A place to call home.", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/lib/bootstrap/css/bootstrap.min.css", "text/css")]
    [InlineData("/brand/bashahishab-logo.png", "image/png")]
    [InlineData("/lib/bootstrap/js/bootstrap.bundle.min.js", "text/javascript")]
    [InlineData("/js/services/http.js", "text/javascript")]
    public async Task LocalFrontendAssetsAreServed(string path, string contentType)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/claims")]
    public async Task BusinessEndpointsAreNotImplemented(string path)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
