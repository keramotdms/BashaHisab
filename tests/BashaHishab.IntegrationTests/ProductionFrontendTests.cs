using System.Globalization;
using BashaHishab.Application.Tenancies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class ProductionFrontendTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public ProductionFrontendTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task LoginKeepsReturnUrlAndNativePasswordSubmission()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var response = await client.GetAsync("/account/login?ReturnUrl=%2Fdashboard");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("__RequestVerificationToken", html);
        Assert.Contains("name=\"ReturnUrl\"", html);
        Assert.Contains("value=\"/dashboard\"", html);
        Assert.Contains("type=\"password\"", html);
        Assert.Contains("required", html);
        Assert.Contains("autocomplete=\"current-password\"", html);
    }

    [Fact]
    public async Task UnknownRouteKeepsNotFoundStatusAndProvidesPublicRecovery()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var response = await client.GetAsync("/unknown-production-page");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Go to homepage", html);
        Assert.Contains("Browse rentals", html);
        Assert.DoesNotContain("Stack Trace", html);
    }

    [Fact]
    public async Task PaginationKeepsFiltersAndEncodesTheirValues()
    {
        var html = await RenderAsync("~/Views/Shared/ModulePagination.cshtml", (2, 76L),
            "/owner/tenants", "?search=A%26B&page=2&unitId=7");
        Assert.Contains("search=A%26B", html);
        Assert.Contains("unitId=7", html);
        Assert.Contains("page=1", html);
        Assert.Contains("page=3", html);
        Assert.Contains("&amp;", html);
        Assert.Contains("rel=\"prev\"", html);
        Assert.Contains("rel=\"next\"", html);
    }

    [Fact]
    public async Task BillCreationKeepsNativeAntiforgeryAndIndexedChargeFields()
    {
        var model = new TenancyDetails(new(7, "<unsafe>", "A", "Active", new DateOnly(2026, 1, 1), null, 26000m, 10, "version"), []);
        var html = await RenderAsync("~/Views/Billing/Create.cshtml", model, "/bills/create/7", "");
        Assert.Contains("__RequestVerificationToken", html);
        Assert.Contains("Lines[0].Amount", html);
        Assert.Contains("Lines[4].Type", html);
        Assert.Contains("data-bill-total", html);
        Assert.Contains("data-first-day", html);
        Assert.Contains("data-confirm", html);
        Assert.Contains("/tenancies/7", html);
    }

    private async Task<string> RenderAsync<T>(string path, T model, string requestPath, string query)
    {
        using var scope = _factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("localhost");
        context.Request.Path = requestPath;
        context.Request.QueryString = new QueryString(query);
        var action = new ActionContext(context, new RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var engine = scope.ServiceProvider.GetRequiredService<IRazorViewEngine>();
        var view = engine.GetView(null, path, false);
        Assert.True(view.Success, string.Join(",", view.SearchedLocations ?? []));
        var data = new ViewDataDictionary<T>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        var tempData = scope.ServiceProvider.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(context);
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        await view.View.RenderAsync(new ViewContext(action, view.View, data, tempData, writer, new HtmlHelperOptions()));
        return writer.ToString();
    }
}
