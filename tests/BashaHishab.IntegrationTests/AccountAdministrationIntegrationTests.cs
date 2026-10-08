using System.Data.Common;
using System.Net;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using BashaHishab.Web.Controllers;
using BashaHishab.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class AccountAdministrationIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public AccountAdministrationIntegrationTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/admin/accounts")]
    [InlineData("/admin/accounts/target")]
    [InlineData("/admin/accounts/target/history")]
    public async Task AdminReadsChallengeAnonymousBeforeResolvingPersistence(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("enable")]
    [InlineData("disable")]
    public async Task AdminCommandsChallengeAnonymousBeforeResolvingPersistence(string action)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.PostAsync($"/admin/accounts/target/{action}", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("enable")]
    [InlineData("disable")]
    public async Task GetCannotExecuteAccountCommands(string action)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync($"/admin/accounts/target/{action}")).StatusCode);
    }

    [Fact]
    public void AdministrationServicesResolveWithRealEfIdentityWithoutOpeningSql()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.IsType<AccountAdministrationService>(scope.ServiceProvider.GetRequiredService<IAccountAdministrationService>());
        Assert.IsType<AccountAdministrationValidationService>(scope.ServiceProvider.GetRequiredService<IAccountAdministrationValidationService>());
    }

    [Fact]
    public void ControllerMetadataProtectsAllRoutesAndDoesNotExposeCrudOrRoleChange()
    {
        var controller = typeof(AdminAccountsController);
        var authorization = Assert.Single(controller.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(AccountPermissions.AccountAdministration, authorization.Policy);
        Assert.Empty(controller.GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
        var actions = controller.GetMethods().Where(x => x.DeclaringType == controller).ToArray();
        Assert.Equal(new[] { "Approve", "Details", "Disable", "Enable", "History", "Index" }, actions.Select(x => x.Name).Order());
        Assert.All(actions.Where(x => x.Name is "Approve" or "Enable" or "Disable"), action =>
        {
            Assert.Single(action.GetCustomAttributes(typeof(HttpPostAttribute), true));
            Assert.Empty(action.GetCustomAttributes(typeof(IgnoreAntiforgeryTokenAttribute), true));
        });
        using var scope = _factory.Services.CreateScope();
        var mvc = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value;
        Assert.Contains(mvc.Filters, filter => filter is AutoValidateAntiforgeryTokenAttribute);
    }

    [AccountApprovalSqlFact]
    public async Task RealIdentityApprovalReachesCommitAndRollsBackStateStampAndHistoryOnFailure()
    {
        // Explicit opt-in against existing development accounts. No credentials are needed,
        // no fixture accounts are created, and a commit fault rolls back every test write.
        var connection = Environment.GetEnvironmentVariable("BASHAHISHAB_ACCOUNT_APPROVAL_VERIFICATION_CONNECTION")!;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = connection }).Build();
        var fault = new ApprovalCommitFault();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        services.AddDbContext<BashaHishabDbContext>(options => options.AddInterceptors(fault));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>();
        var admin = await database.Users.SingleAsync(x => x.PrimaryRole == "admin" && x.ApprovalStatus == "Approved" && x.IsEnabled);
        var target = await database.Users.AsNoTracking().OrderBy(x => x.Id)
            .FirstAsync(x => x.PrimaryRole == "landlord" && x.ApprovalStatus == "PendingApproval");
        var stamp = target.SecurityStamp;
        var concurrency = target.ConcurrencyStamp;
        var historyCount = await database.Set<BashaHishab.Domain.Accounts.AccountLifecycleEvent>()
            .CountAsync(x => x.AccountUserId == target.Id);
        var principal = await scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>().CreateAsync(admin);
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        { RequestServices = scope.ServiceProvider, User = principal };
        try
        {
            var service = scope.ServiceProvider.GetRequiredService<IAccountAdministrationService>();
            await Assert.ThrowsAsync<ApprovalCommitException>(() => service.ApproveAsync(new(target.Id, concurrency!)));
            Assert.True(fault.ReachedCommit);
            database.ChangeTracker.Clear();
            var unchanged = await database.Users.AsNoTracking().SingleAsync(x => x.Id == target.Id);
            Assert.Equal("PendingApproval", unchanged.ApprovalStatus);
            Assert.Equal(target.IsEnabled, unchanged.IsEnabled);
            Assert.Equal(stamp, unchanged.SecurityStamp);
            Assert.Equal(concurrency, unchanged.ConcurrencyStamp);
            Assert.Equal(historyCount, await database.Set<BashaHishab.Domain.Accounts.AccountLifecycleEvent>()
                .CountAsync(x => x.AccountUserId == target.Id));
        }
        finally
        {
            scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = null;
        }
    }

    private sealed class ApprovalCommitException : Exception;

    private sealed class ApprovalCommitFault : DbTransactionInterceptor
    {
        public bool ReachedCommit { get; private set; }

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            ReachedCommit = true;
            throw new ApprovalCommitException();
        }
    }
}

public sealed class AccountApprovalSqlFactAttribute : FactAttribute
{
    public AccountApprovalSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASHAHISHAB_ACCOUNT_APPROVAL_VERIFICATION_CONNECTION")))
            Skip = "Opt in with a migrated development SQL database containing an Approved Admin and Pending Landlord; test approval writes are rolled back.";
    }
}
