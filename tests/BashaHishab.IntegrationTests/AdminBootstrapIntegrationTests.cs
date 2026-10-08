using System.Diagnostics;
using System.Net;
using System.Reflection;
using BashaHishab.Application.Accounts;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using BashaHishab.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class AdminBootstrapIntegrationTests
{
    [Fact]
    public async Task ServiceStagePropagatesToCommandActivityAcrossAwaitWithoutPersistence()
    {
        using var diagnostics = new Activity("AdminBootstrap").Start();
        await Task.Run(() =>
        {
            var setStage = typeof(AdminBootstrapService).GetMethod("SetDiagnosticStage", BindingFlags.NonPublic | BindingFlags.Static)!;
            setStage.Invoke(null, ["TransactionCommit"]);
        });
        Assert.Equal("TransactionCommit", diagnostics.GetTagItem("bootstrap.stage"));
    }

    [Fact]
    public void FailureDiagnosticsPreserveStageAndTypesWithoutCredentialText()
    {
        const string privateText = "SecretPassword;Email=private@example.com;Phone=+8801700000001;Server=private-host";
        var failure = new InvalidOperationException(privateText,
            new ArgumentException(privateText, privateText));
        var diagnostics = string.Join('\n', AdminBootstrapCommand.DescribeFailure("IdentityUserCreation", failure));
        Assert.Contains("Bootstrap failure stage: IdentityUserCreation", diagnostics);
        Assert.Contains("System.InvalidOperationException", diagnostics);
        Assert.Contains("System.ArgumentException", diagnostics);
        Assert.Contains("HResult=0x", diagnostics);
        Assert.Contains("No automatic retry", diagnostics);
        Assert.DoesNotContain(privateText, diagnostics);
        Assert.DoesNotContain("SecretPassword", diagnostics);
        Assert.DoesNotContain("private@example.com", diagnostics);
        Assert.DoesNotContain("+8801700000001", diagnostics);
        Assert.DoesNotContain("private-host", diagnostics);
    }

    [Fact]
    public void RecognizedFrameworkErrorUsesFixedDescriptionWithoutInterpolatedValues()
    {
        var failure = new InvalidOperationException("Unable to resolve service for type 'SecretPassword' while activating 'private@example.com'.");
        var diagnostics = string.Join('\n', AdminBootstrapCommand.DescribeFailure("BootstrapServiceResolution", failure));
        Assert.Contains("dependency injection could not resolve a required service", diagnostics);
        Assert.DoesNotContain("SecretPassword", diagnostics);
        Assert.DoesNotContain("private@example.com", diagnostics);
    }

    [Fact]
    public void AggregateDiagnosticsIncludeInnerTypesAndLimitNestedOutput()
    {
        Exception failure = new ArgumentException("SecretPassword", "entities");
        for (var depth = 0; depth < 12; depth++) failure = new AggregateException("SecretPassword", failure);
        var diagnostics = AdminBootstrapCommand.DescribeFailure("LifecycleHistoryPreparation", failure);
        Assert.True(diagnostics.Count <= 48);
        Assert.DoesNotContain(diagnostics, line => line.Contains("SecretPassword", StringComparison.Ordinal));
        Assert.Contains(diagnostics, line => line.Contains("System.AggregateException", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RealIdentityRegistrationAndInvalidBootstrapNeedNoSqlConnection()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IAdminBootstrapService>();
        Assert.IsType<AdminBootstrapService>(service);
        Assert.False((await service.CreateAsync(new("", "", null, ""), "")).Succeeded);
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { PrimaryRole = "admin", ApprovalStatus = "Approved", IsEnabled = true };
        foreach (var validator in manager.PasswordValidators)
            Assert.False((await validator.ValidateAsync(manager, user, "weak")).Succeeded);
        var hash = manager.PasswordHasher.HashPassword(user, "offline-validator-test-only");
        Assert.NotEqual("offline-validator-test-only", hash);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            manager.PasswordHasher.VerifyHashedPassword(user, hash, "offline-validator-test-only"));
    }

    [Fact]
    public void AdminGateSqlLocksEntireRoleRangeWithoutApprovalOrEnabledFilter()
    {
        using var database = new BashaHishabDbContext(new DbContextOptionsBuilder<BashaHishabDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=True").Options);
        var sql = AdminBootstrapService.InitialAdminQuery(database).ToQueryString();
        Assert.Contains("UPDLOCK, HOLDLOCK", sql);
        Assert.Contains("WHERE [PrimaryRole] = N'admin'", sql);
        Assert.DoesNotContain("[IsEnabled] =", sql);
        Assert.DoesNotContain("[ApprovalStatus] =", sql);
    }

    [Fact]
    public async Task BootstrapHasNoWebEndpointAndHelpDoesNotStartServerOrConnect()
    {
        Assert.Equal(0, await AdminBootstrapCommand.RunAsync(["--help"]));
        Assert.Equal(1, await AdminBootstrapCommand.RunAsync(["--password", "never-echo-this"]));
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost") });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/bootstrap-admin")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/admin/bootstrap")).StatusCode);
    }
}
