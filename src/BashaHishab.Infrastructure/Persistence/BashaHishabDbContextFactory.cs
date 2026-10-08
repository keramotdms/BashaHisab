using BashaHishab.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class BashaHishabDbContextFactory : IDesignTimeDbContextFactory<BashaHishabDbContext>
{
    public BashaHishabDbContext CreateDbContext(string[] args)
    {
        // Tooling uses environment variables, independent of the current working directory.
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var options = new DbContextOptionsBuilder<BashaHishabDbContext>();
        options.UseSqlServer(SqlServerConfiguration.GetRequiredConnectionString(configuration));

        return new BashaHishabDbContext(options.Options);
    }
}
