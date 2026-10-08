using System.Net;
using System.Reflection;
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

public sealed class PublicListingIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("Page=0")]
    [InlineData("PageSize=101")]
    [InlineData("Bedrooms=1.5")]
    [InlineData("Bathrooms=2147483648")]
    [InlineData("MinPrice=bad")]
    [InlineData("MinPrice=200&MaxPrice=100")]
    [InlineData("Audience=unapproved")]
    public async Task InvalidAnonymousSearchReturnsFormFeedbackWithoutPersistence(string query)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync("/listings?" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Browse rentals", html);
        Assert.Contains("role=\"alert\"", html);
        Assert.DoesNotContain("matching listings", html);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task InvalidDirectIdIsNotFoundWithoutSqlOrLogin()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/listings/0")).StatusCode);
    }

    [Fact]
    public void PublicRoutesAreAnonymousQueriesWithNoWriteOrContactAction()
    {
        var type = typeof(PublicListingsController);
        Assert.NotNull(type.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Empty(type.GetCustomAttributes<AuthorizeAttribute>());
        var actions = type.GetMethods().Where(m => m.DeclaringType == type).ToArray();
        Assert.Equal(2, actions.Length);
        Assert.All(actions, action => Assert.NotNull(action.GetCustomAttribute<HttpGetAttribute>()));
        Assert.All(actions, action => Assert.Null(action.GetCustomAttribute<HttpPostAttribute>()));
    }

    [Fact]
    public void RealQueriesCompileEligibilityAllFiltersAndPublicProjectionWithoutOpeningConnection()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var service = Assert.IsType<PublicListingService>(scope.ServiceProvider.GetRequiredService<IPublicListingService>());
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var date = new DateOnly(2026, 10, 5);
        var filtered = new PublicListingQuery("%' OR 1=1 --", 100m, 500m, 2, 1, "Apartment", ListingAudienceType.SmallFamily);
        var cards = Assert.IsAssignableFrom<IQueryable<PublicListingCard>>(service.GetType().GetMethod("Cards", flags)!.Invoke(service, [filtered, date]));
        var sql = cards.OrderBy(c => c.Id).Skip(25).Take(25).ToQueryString();
        Assert.Contains("Published", sql);
        Assert.Contains("AvailableFrom", sql);
        Assert.Contains("Active", sql);
        Assert.Contains("NOT EXISTS", sql);
        Assert.Contains("Latin1_General_100_CI_AS", sql);
        Assert.Contains("listing_audiences", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("FETCH NEXT", sql);
        Assert.Contains("DECLARE @", sql); // Parameters, not executable search fragments.
        Assert.DoesNotContain("PasswordHash", sql);
        Assert.DoesNotContain("AspNetUsers", sql);
        Assert.Contains("listing_images", sql);
        Assert.DoesNotContain("StorageKey", sql);
        Assert.DoesNotContain("FileSizeBytes", sql);
        var details = Assert.IsAssignableFrom<IQueryable<PublicListingDetails>>(service.GetType().GetMethod("Details", flags)!.Invoke(service, [7L, date]));
        var detailSql = details.Take(2).ToQueryString();
        Assert.Contains("Published", detailSql);
        Assert.Contains("NOT EXISTS", detailSql);
        Assert.Contains("FullName", detailSql);
        Assert.Contains("listing_audiences", detailSql);
        Assert.Contains("listing_images", detailSql);
        Assert.DoesNotContain("StorageKey", detailSql);
        foreach (var privateField in new[] { "PhoneNumber", "Email", "SecurityStamp", "PasswordHash", "ApprovalStatus", "billing", "moderation_history" })
            Assert.DoesNotContain(privateField, detailSql);
    }
}
