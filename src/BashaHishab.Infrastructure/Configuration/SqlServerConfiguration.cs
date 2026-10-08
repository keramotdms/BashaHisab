using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace BashaHishab.Infrastructure.Configuration;

public static class SqlServerConfiguration
{
    public const string ConnectionName = "DefaultConnection";

    public static string? GetOptionalConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        try
        {
            var settings = new SqlConnectionStringBuilder(connectionString);
            if (string.IsNullOrWhiteSpace(settings.DataSource) || string.IsNullOrWhiteSpace(settings.InitialCatalog))
            {
                throw new ArgumentException("Server and database are required.");
            }
        }
        catch (ArgumentException)
        {
            // Do not include credentials or the original parser exception in diagnostics.
            throw new InvalidOperationException("DefaultConnection must be a valid SQL Server connection string with Server and Database.");
        }

        return connectionString;
    }

    public static string GetRequiredConnectionString(IConfiguration configuration) =>
        GetOptionalConnectionString(configuration)
        ?? throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection before using persistence or EF tooling.");
}
