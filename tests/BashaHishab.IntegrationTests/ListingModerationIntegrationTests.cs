using System.Net;
using System.Reflection;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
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

public sealed class ListingModerationIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/admin/listings")]
    [InlineData("/admin/listings/7")]
    [InlineData("/admin/listings/7/history")]
    public async Task ReviewAndHistoryRequireLoginWithoutSql(string route)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
    }
    [Theory]
    [InlineData("hide")]
    [InlineData("restore")]
    public async Task CommandsAreProtectedAndCannotBePerformedByGet(string command)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var route = "/admin/listings/7/" + command;
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.PostAsync(route, new FormUrlEncodedContent([]))).StatusCode);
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
    public async Task RealAdapterDeniesActorlessReadsAndWritesBeforeSql()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IListingModerationService>();
        Assert.IsType<ListingModerationService>(service);
        Assert.Equal(ListingModerationOutcome.Forbidden, (await service.ListAsync(new())).Outcome);
        Assert.Equal(ListingModerationOutcome.Forbidden, (await service.GetAsync(7)).Outcome);
        Assert.Equal(ListingModerationOutcome.Forbidden, (await service.HistoryAsync(7, new())).Outcome);
        Assert.Equal(ListingModerationOutcome.Forbidden, (await service.HideAsync(7, new(null, null))).Outcome);
        Assert.Equal(ListingModerationOutcome.Forbidden, (await service.RestoreAsync(7, new(null, null))).Outcome);
    }
    [Fact]
    public void PolicyAndAntiforgeryProtectAllCommandsWithNoOverpostingContract()
    {
        var controller = typeof(AdminListingsController);
        Assert.Equal(AccountPermissions.ListingModeration, Assert.Single(controller.GetCustomAttributes<AuthorizeAttribute>()).Policy);
        Assert.Empty(controller.GetCustomAttributes<AllowAnonymousAttribute>());
        foreach (var name in new[] { "Hide", "Restore" })
        {
            var method = controller.GetMethod(name)!;
            Assert.NotNull(method.GetCustomAttribute<HttpPostAttribute>());
            Assert.Null(method.GetCustomAttribute<IgnoreAntiforgeryTokenAttribute>());
        }
        using var scope = factory.Services.CreateScope();
        Assert.Contains(scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value.Filters, f => f is AutoValidateAntiforgeryTokenAttribute);
        Assert.Equal(new[] { "ExpectedVersion", "Reason" }, typeof(ListingModerationRequest).GetProperties().Select(p => p.Name));
    }
    [Fact]
    public void RealQueriesCompileMinimalMetadataHistoryOwnerReasonAndLockAnchors()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IListingModerationService>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var summaries = Assert.IsAssignableFrom<IQueryable<AdminListingSummary>>(service.GetType().GetMethod("Summaries", flags)!.Invoke(service, []));
        Assert.Contains("OFFSET", summaries.OrderBy(l => l.Id).Skip(25).Take(25).ToQueryString());
        var details = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("DetailsQuery", flags)!.Invoke(service, [7L]));
        var sql = details.ToQueryString();
        foreach (var privateField in new[] { "PasswordHash", "SecurityStamp", "PhoneNumber", "Email", "StorageKey", "inquiry_messages", "tenancies", "payment_submissions" })
            Assert.DoesNotContain(privateField, sql);
        Assert.Contains("listing_images", sql);
        Assert.Contains("listing_audiences", sql);
        var history = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("HistoryRows", flags)!.Invoke(service, [7L]));
        Assert.Contains("[ListingId] =", history.ToQueryString());
        Assert.Contains("DESC", history.ToQueryString());
        foreach (var (name, args) in new[] { ("LockedUnit", new object[] { 7L }), ("LockedListing", new object[] { 42L, 7L }) })
        {
            var query = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod(name, flags)!.Invoke(service, args));
            Assert.Contains("UPDLOCK, HOLDLOCK", query.ToQueryString());
            Assert.Contains("@p0", query.ToQueryString());
        }
        var owner = scope.ServiceProvider.GetRequiredService<IListingLifecycleService>();
        var ownerDetails = Assert.IsAssignableFrom<IQueryable>(owner.GetType().GetMethod("DetailsQuery", flags)!.Invoke(owner, [7L, "owner-probe"]));
        var ownerSql = ownerDetails.ToQueryString();
        Assert.Contains("LandlordId", ownerSql);
        Assert.Contains("moderation_history", ownerSql);
        Assert.Contains("Reason", ownerSql);
        Assert.DoesNotContain("ModeratorUserId", ownerSql);
        Assert.DoesNotContain("AccountUserId", ownerSql);
    }
}
