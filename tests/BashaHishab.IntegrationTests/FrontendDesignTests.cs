using System.Net;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Web.ViewModels.Accounts;
using BashaHishab.Web.Views.Shared.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BashaHishab.IntegrationTests;

public sealed class FrontendDesignTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FrontendDesignTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/account/login")]
    [InlineData("/account/register/landlord")]
    [InlineData("/account/register/tenant")]
    public async Task AnonymousAccountPagesRenderBlazorShellWithoutDatabase(string route)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync(route);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("platform-header", html);
        Assert.Contains("account-welcome", html);
        Assert.Contains("platform-footer", html);
        Assert.Contains("__RequestVerificationToken", html);
        Assert.DoesNotContain("/admin/accounts", html);
    }

    [Theory]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true, true, false)]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, true, false, true)]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true, false, false)]
    [InlineData(AccountRole.Admin, AccountApproval.PendingApproval, true, false, false)]
    [InlineData(AccountRole.Landlord, AccountApproval.PendingApproval, true, false, false)]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, false, false, false)]
    public async Task WorkspaceNavigationUsesExistingPermissions(AccountRole role, AccountApproval approval,
        bool enabled, bool adminLinks, bool ownerLinks)
    {
        var html = await RenderAsync<WorkspaceNavigation>(new Dictionary<string, object?>
        {
            ["Actor"] = new BusinessActor("actor", role, approval, enabled),
            ["Path"] = "/account/status"
        });
        Assert.Equal(adminLinks, html.Contains("/admin/accounts", StringComparison.Ordinal));
        Assert.Equal(adminLinks, html.Contains("/admin/listings", StringComparison.Ordinal));
        Assert.Equal(ownerLinks, html.Contains("/owner/properties", StringComparison.Ordinal));
        Assert.Equal(approval == AccountApproval.Approved && enabled, html.Contains("/payments", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RentalCardEncodesPublicLabelsAndProvidesMissingImageState()
    {
        var html = await RenderAsync<RentalCard>(new Dictionary<string, object?>
        {
            ["Listing"] = new PublicListingCard { Id = 7, Title = "<script>alert(1)</script>", Area = "Badda", CityTown = "Dhaka", Bedrooms = 2, Bathrooms = 1, AdvertisedRent = 14000 }
        });
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("Listing image unavailable", html);
        Assert.Contains("/listings/7", html);
        Assert.DoesNotContain("/account", html);
    }

    [Fact]
    public async Task AnonymousDashboardRequiresLogin()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync("/dashboard");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task HeaderMakesBothRegistrationPathsAndLoginDiscoverable()
    {
        var html = await RenderAsync<PlatformHeader>(new());
        Assert.Contains("/account/login", html);
        Assert.Contains(">Login<", html);
        Assert.Contains("/account/register/landlord", html);
        Assert.Contains("/account/register/tenant", html);
        Assert.Contains("/brand/bashahishab-logo.png", html);
    }

    [Fact]
    public async Task AuthenticatedHeaderHasDashboardSettingsAndProtectedSignOut()
    {
        var html = await RenderAsync<PlatformHeader>(new()
        {
            ["Actor"] = new BusinessActor("actor", AccountRole.Tenant, AccountApproval.Approved, true),
            ["AntiforgeryToken"] = "encoded<token>"
        });
        Assert.Contains("/dashboard", html);
        Assert.Contains("/account/status", html);
        Assert.Contains("action=\"/account/logout\" method=\"post\"", html);
        Assert.Contains("__RequestVerificationToken", html);
        Assert.Contains("encoded&lt;token&gt;", html);
    }

    [Theory]
    [InlineData(AccountRole.Landlord)]
    [InlineData(AccountRole.Tenant)]
    public async Task PendingDashboardDoesNotExposeProtectedOwnerActionsOrInventBalances(AccountRole role)
    {
        var html = await RenderAsync<EverydayDashboard>(new()
        {
            ["Model"] = new DashboardPage(new("actor", role, AccountApproval.PendingApproval, true))
        });
        Assert.Contains("waiting for approval", html);
        Assert.Contains("/listings", html);
        Assert.DoesNotContain("/owner/", html);
        Assert.DoesNotContain("metric-card", html);
    }

    [Fact]
    public async Task TenantDashboardShowsExistingActionsWithoutOwnerDataOrAssumedFinancialFigures()
    {
        var html = await RenderAsync<EverydayDashboard>(new()
        {
            ["Model"] = new DashboardPage(new("actor", AccountRole.Tenant, AccountApproval.Approved, true))
        });
        Assert.Contains("Find your next home", html);
        Assert.DoesNotContain("/owner/", html);
        Assert.DoesNotContain("metric-card", html);
        Assert.Contains("/bills", html);
        Assert.Contains("/maintenance", html);
    }

    [Theory]
    [InlineData(AccountRole.Landlord, true, false)]
    [InlineData(AccountRole.Tenant, false, true)]
    [InlineData(AccountRole.Admin, false, false)]
    public async Task BusinessDashboardContentIsSeparatedByRole(AccountRole role, bool portfolio, bool discovery)
    {
        var html = await RenderAsync<EverydayDashboard>(new()
        {
            ["Model"] = new DashboardPage(new("actor", role, AccountApproval.Approved, true))
        });
        Assert.Equal(portfolio, html.Contains("/owner/properties", StringComparison.Ordinal));
        Assert.Equal(discovery, html.Contains("Find your next home", StringComparison.Ordinal));
        Assert.Equal(role == AccountRole.Admin, html.Contains("/admin/overview", StringComparison.Ordinal));
        Assert.Equal(role != AccountRole.Admin, html.Contains("/payments", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(AccountRole.Landlord)]
    [InlineData(AccountRole.Tenant)]
    [InlineData(AccountRole.Admin)]
    public async Task DisabledDashboardDoesNotRenderAnyBusinessModules(AccountRole role)
    {
        var html = await RenderAsync<EverydayDashboard>(new()
        {
            ["Model"] = new DashboardPage(new("actor", role, AccountApproval.Approved, false))
        });
        Assert.DoesNotContain("/owner/", html);
        Assert.DoesNotContain("/admin/", html);
        Assert.DoesNotContain("Find your next home", html);
        Assert.Contains("Dashboard access is unavailable", html);
    }

    [Theory]
    [InlineData(AccountRole.Landlord, false)]
    [InlineData(AccountRole.Tenant, true)]
    [InlineData(AccountRole.Admin, false)]
    public async Task SidebarDiscoveryModuleBelongsToTenantWorkspace(AccountRole role, bool discovery)
    {
        var html = await RenderAsync<WorkspaceNavigation>(new()
        {
            ["Actor"] = new BusinessActor("actor", role, AccountApproval.Approved, true)
        });
        Assert.Equal(discovery, html.Contains("Find a rental", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/tenancies/12", true)]
    [InlineData("/bills/12", true)]
    [InlineData("/payments/12/receipt", true)]
    [InlineData("/ledgers/12", true)]
    [InlineData("/agreements/tenancy/12", true)]
    [InlineData("/maintenance/12", true)]
    [InlineData("/inquiries/12", true)]
    [InlineData("/listings/12", false)]
    [InlineData("/", false)]
    [InlineData("/account/login", false)]
    [InlineData("/bills-unrelated", false)]
    public void SharedPrivatePagesKeepWorkspaceWithoutCapturingPublicRoutes(string path, bool workspace)
    {
        var actor = new BusinessActor("actor", AccountRole.Tenant, AccountApproval.Approved, true);
        Assert.Equal(workspace, WorkspacePresentation.UsesWorkspace(actor, path));
        Assert.False(WorkspacePresentation.UsesWorkspace(null, path));
        Assert.False(WorkspacePresentation.UsesWorkspace(actor with { IsEnabled = false }, path));
    }

    [Fact]
    public async Task NestedDraftRouteHasExactlyOneCurrentNavigationLink()
    {
        var html = await RenderAsync<WorkspaceNavigation>(new()
        {
            ["Actor"] = new BusinessActor("actor", AccountRole.Landlord, AccountApproval.Approved, true),
            ["Path"] = "/owner/listings/drafts/12"
        });
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "aria-current=\"page\""));
        Assert.Contains("href=\"/owner/listings/drafts\" class=\"active\"", html);
        Assert.Contains(">Portfolio</h2>", html);
        Assert.Contains(">Rentals</h2>", html);
        Assert.Contains(">Money</h2>", html);
        Assert.DoesNotContain("/admin/", html);
    }

    [Fact]
    public async Task MissingRentalSummaryIsNotPresentedAsAZeroBalance()
    {
        var html = await RenderAsync<TenantDashboard>(new()
        {
            ["Model"] = new DashboardPage(new("actor", AccountRole.Tenant, AccountApproval.Approved, true))
        });
        Assert.Contains("summary is unavailable", html);
        Assert.DoesNotContain("0.00", html);
        Assert.DoesNotContain("Verified", html);
    }

    private async Task<string> RenderAsync<T>(Dictionary<string, object?> parameters) where T : IComponent
    {
        using var scope = _factory.Services.CreateScope();
        await using var renderer = new HtmlRenderer(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var component = await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters));
            return component.ToHtmlString();
        });
    }
}
