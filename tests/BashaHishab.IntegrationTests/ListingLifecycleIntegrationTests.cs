using System.Net;
using System.Reflection;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Infrastructure.Persistence;
using BashaHishab.Web.Controllers;
using BashaHishab.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class ListingLifecycleIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/owner/listings")]
    [InlineData("/owner/listings/7/lifecycle")]
    public async Task OwnerReadScreensChallengeAnonymousWithoutSql(string route)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("close")]
    public async Task CommandsRequireLoginAndCannotBeExecutedByGet(string command)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var route = "/owner/listings/7/" + command;
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync(route)).StatusCode);
        var response = await client.PostAsync(route, new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public void CommandsUseOwnerPolicyAntiforgeryAndNoClientStateOrOwnerFields()
    {
        var controller = typeof(OwnerListingLifecycleController);
        Assert.Equal(AccountPermissions.Landlord, Assert.Single(controller.GetCustomAttributes<AuthorizeAttribute>()).Policy);
        Assert.Empty(controller.GetCustomAttributes<AllowAnonymousAttribute>());
        foreach (var name in new[] { "Pause", "Close" })
        {
            var action = controller.GetMethod(name)!;
            Assert.NotNull(action.GetCustomAttribute<HttpPostAttribute>());
            Assert.Null(action.GetCustomAttribute<IgnoreAntiforgeryTokenAttribute>());
        }
        using var scope = factory.Services.CreateScope();
        Assert.Contains(scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value.Filters,
            f => f is AutoValidateAntiforgeryTokenAttribute);
        Assert.Equal(new[] { "ExpectedVersion" }, typeof(ListingLifecycleRequest).GetProperties().Select(p => p.Name));
    }

    private static ServiceProvider RealProvider()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task RealServiceDeniesActorlessOperationsBeforeOpeningSql()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IListingLifecycleService>();
        Assert.IsType<ListingLifecycleService>(service);
        Assert.Equal(ListingLifecycleOutcome.Forbidden, (await service.ListAsync(new())).Outcome);
        Assert.Equal(ListingLifecycleOutcome.Forbidden, (await service.GetAsync(7)).Outcome);
        Assert.Equal(ListingLifecycleOutcome.Forbidden, (await service.PauseAsync(7, new(null))).Outcome);
        Assert.Equal(ListingLifecycleOutcome.Forbidden, (await service.CloseAsync(7, new(null))).Outcome);
    }

    [Fact]
    public void OwnerQueriesAndLockOrderQueriesTranslateWithParameterization()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IListingLifecycleService>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var summaries = Assert.IsAssignableFrom<IQueryable<OwnerListingState>>(service.GetType().GetMethod("Summaries", flags)!.Invoke(service, ["owner-probe"]));
        var sql = summaries.OrderBy(l => l.Id).Skip(25).Take(25).ToQueryString();
        Assert.Contains("LandlordId", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("FETCH NEXT", sql);
        var details = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("DetailsQuery", flags)!.Invoke(service, [7L, "owner-probe"]));
        var detailSql = details.ToQueryString();
        Assert.Contains("LandlordId", detailSql);
        Assert.Contains("RowVersion", detailSql);
        Assert.DoesNotContain("AspNetUsers", detailSql);
        var unit = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("LockedOwnedUnit", flags)!.Invoke(service, [7L, "owner-probe"]));
        var listing = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("LockedListing", flags)!.Invoke(service, [42L, 7L]));
        foreach (var query in new[] { unit, listing })
        {
            Assert.Contains("UPDLOCK, HOLDLOCK", query.ToQueryString());
            Assert.Contains("@p0", query.ToQueryString());
        }
    }

    [Fact]
    public void BrowseAndDirectDetailQueriesRetainTheSamePublishedOnlyPredicate()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IPublicListingService>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var date = new DateOnly(2026, 10, 5);
        var cards = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("Cards", flags)!.Invoke(service, [new PublicListingQuery(), date]));
        var detail = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("Details", flags)!.Invoke(service, [42L, date]));
        foreach (var query in new[] { cards, detail })
        {
            var sql = query.ToQueryString();
            Assert.Contains("= N'Published'", sql);
            Assert.Contains("AvailableFrom", sql);
            Assert.Contains("NOT EXISTS", sql);
            Assert.DoesNotContain("listing_activity", sql);
        }
    }
}
