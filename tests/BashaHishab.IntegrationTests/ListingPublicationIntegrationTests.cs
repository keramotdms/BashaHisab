using System.Net;
using System.Reflection;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Marketplace;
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

public sealed class ListingPublicationIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task PublicationChallengesAnonymousWithoutResolvingSql()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.PostAsync("/owner/listings/7/publish", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task GetCannotPublish()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync("/owner/listings/7/publish")).StatusCode);
    }

    [Fact]
    public void RouteHasOwnerPolicyAndGlobalAntiforgery()
    {
        var type = typeof(OwnerListingPublicationController);
        Assert.Equal(AccountPermissions.Landlord, Assert.Single(type.GetCustomAttributes<AuthorizeAttribute>()).Policy);
        var command = type.GetMethod("Publish")!;
        Assert.NotNull(command.GetCustomAttribute<HttpPostAttribute>());
        Assert.Null(command.GetCustomAttribute<HttpGetAttribute>());
        Assert.Empty(type.GetCustomAttributes<AllowAnonymousAttribute>());
        Assert.Null(command.GetCustomAttribute<IgnoreAntiforgeryTokenAttribute>());
        using var scope = factory.Services.CreateScope();
        Assert.Contains(scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value.Filters,
            f => f is AutoValidateAntiforgeryTokenAttribute);
    }

    [Fact]
    public void RealServiceCompilesParameterizedUnitAndListingLockQueriesWithoutOpeningSql()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var service = Assert.IsType<ListingPublicationService>(scope.ServiceProvider.GetRequiredService<IListingPublicationService>());
        var type = service.GetType();
        var unitQuery = Assert.IsAssignableFrom<IQueryable>(type.GetMethod("LockedOwnedUnit", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(service, [7L, "owner-probe"]));
        var unitSql = unitQuery.ToQueryString();
        Assert.Contains("UPDLOCK, HOLDLOCK", unitSql);
        Assert.Contains("LandlordId", unitSql);
        Assert.Contains("@p0", unitSql);
        var listingQuery = Assert.IsAssignableFrom<IQueryable>(type.GetMethod("LockedListing", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(service, [42L, 7L]));
        var listingSql = listingQuery.ToQueryString();
        Assert.Contains("UPDLOCK, HOLDLOCK", listingSql);
        Assert.Contains("@p0", listingSql);
        Assert.Contains("UnitId", listingSql);
        var context = scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>();
        var index = Assert.Single(context.Model.FindEntityType(typeof(RentalListing))!.GetIndexes(), i => i.GetDatabaseName() == "IX_rental_listings_UnitId_Filtered");
        Assert.True(index.IsUnique);
        Assert.Equal("[Status] = 'Published'", index.GetFilter());
    }
}
