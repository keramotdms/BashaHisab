using BashaHishab.Infrastructure;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class PersistenceConfigurationTests
{
    [Fact]
    public void ConfiguredContextUsesSqlServerAndInitialSchemaWithoutDatabaseCreation()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=BashaHishab_Foundation;Integrated Security=True;Encrypt=True"
        }).Build();
        var services = new ServiceCollection().AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>();

        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
        Assert.Equal(31, context.Model.GetEntityTypes().Count());
        Assert.Single(context.Database.GetMigrations());
    }

    [Fact]
    public void UnconfiguredShellCanComposeButPersistenceRequiresExplicitConfiguration()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection().AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var error = Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>());

        Assert.Contains("ConnectionStrings__DefaultConnection", error.Message);
    }

    [Fact]
    public void MalformedConfigurationFailsWithoutLeakingTheSuppliedValue()
    {
        const string invalidValue = "invalid-key=DO-NOT-DISCLOSE";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = invalidValue
        }).Build();

        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructure(configuration));

        Assert.DoesNotContain("DO-NOT-DISCLOSE", error.ToString());
    }
}
