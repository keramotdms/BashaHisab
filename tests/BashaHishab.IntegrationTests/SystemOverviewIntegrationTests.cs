using System.Net;
using System.Reflection;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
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

public sealed class SystemOverviewIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task OverviewRequiresLoginAndExposesNoPostAction()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync("/admin/overview");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PostAsync("/admin/overview", new FormUrlEncodedContent([]))).StatusCode);
    }

    [Fact]
    public void OnlyReadActionUsesSpecificSystemCountsPolicyAndNoStore()
    {
        var controller = typeof(AdminOverviewController);
        Assert.Equal(AccountPermissions.SystemCounts, Assert.Single(controller.GetCustomAttributes<AuthorizeAttribute>()).Policy);
        Assert.Empty(controller.GetCustomAttributes<AllowAnonymousAttribute>());
        var actions = controller.GetMethods().Where(m => m.DeclaringType == controller).ToArray();
        var action = Assert.Single(actions);
        Assert.NotNull(action.GetCustomAttribute<HttpGetAttribute>());
        Assert.Null(action.GetCustomAttribute<HttpPostAttribute>());
        Assert.True(controller.GetCustomAttribute<ResponseCacheAttribute>()!.NoStore);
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
    public async Task RealServiceDeniesActorlessQueryWithoutSqlOrTracking()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = Assert.IsType<SystemOverviewService>(scope.ServiceProvider.GetRequiredService<ISystemOverviewService>());
        var result = await service.GetAsync();
        Assert.Equal(SystemOverviewOutcome.Forbidden, result.Outcome);
        Assert.Null(result.Data);
        Assert.Empty(scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>().ChangeTracker.Entries());
    }

    [Fact]
    public void RealAggregateQueriesTranslateAllExistingStatusesWithoutPrivateColumns()
    {
        using var provider = RealProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISystemOverviewService>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var accounts = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("AccountsQuery", flags)!.Invoke(service, []));
        var listings = Assert.IsAssignableFrom<IQueryable>(service.GetType().GetMethod("ListingsQuery", flags)!.Invoke(service, []));
        var accountSql = accounts.ToQueryString();
        var listingSql = listings.ToQueryString();
        Assert.Contains("COUNT_BIG", accountSql);
        Assert.Contains("COUNT_BIG", listingSql);
        foreach (var role in new[] { "admin", "landlord", "tenant" }) Assert.Contains(role, accountSql);
        foreach (var field in new[] { "ApprovalStatus", "PendingApproval", "Approved", "IsEnabled" }) Assert.Contains(field, accountSql);
        foreach (var status in Enum.GetNames<BashaHishab.Domain.Marketplace.ListingStatus>()) Assert.Contains(status, listingSql);
        foreach (var sql in new[] { accountSql, listingSql })
        {
            foreach (var privateField in new[] { "FullName", "Email", "PhoneNumber", "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "UserName", "Description", "Title", "OwnerId", "TenantId" })
                Assert.DoesNotContain(privateField, sql);
            Assert.DoesNotContain("JOIN", sql);
            Assert.DoesNotContain("UPDATE", sql);
            Assert.DoesNotContain("INSERT", sql);
            Assert.DoesNotContain("DELETE", sql);
        }
        Assert.Empty(scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>().ChangeTracker.Entries());
    }
}
