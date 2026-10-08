using System.Diagnostics;
using System.Text;
using BashaHishab.Application.Accounts;
using Microsoft.Data.SqlClient;

namespace BashaHishab.Web.Security;

public static class AdminBootstrapCommand
{
    public static async Task<int> RunAsync(string[] arguments)
    {
        if (arguments.Length == 1 && arguments[0] == "--help")
        {
            Console.WriteLine("bootstrap-admin: explicit initial Admin setup; no web server or migration is started.");
            Console.WriteLine("Configure BootstrapAdmin__FullName, BootstrapAdmin__PhoneNumber, optional BootstrapAdmin__Email, BootstrapAdmin__OperatorIdentifier and ConnectionStrings__DefaultConnection.");
            Console.WriteLine("Password is entered privately at the terminal, or supplied via secret configuration BootstrapAdmin:Password. Never pass a password as a command argument.");
            return 0;
        }
        if (arguments.Length != 0)
        {
            return Fail(["Bootstrap failure stage: ArgumentValidation",
                "Unsupported bootstrap arguments. Use bootstrap-admin --help. Password arguments are not accepted."]);
        }

        using var diagnostics = new Activity("AdminBootstrap").Start();
        diagnostics.SetTag("bootstrap.stage", "ConfigurationLoading");
        int Failure(IEnumerable<string> errors) => Fail(new[]
            { $"Bootstrap failure stage: {diagnostics.GetTagItem("bootstrap.stage")}" }.Concat(errors));
        try
        {
            var builder = WebApplication.CreateBuilder(Array.Empty<string>());
            // Command failures must not dump SQL/configuration/credential details to the console.
            builder.Logging.ClearProviders();
            var configuration = builder.Configuration;
            diagnostics.SetTag("bootstrap.stage", "InputValidation");
            var request = new AdminBootstrapRequest(configuration["BootstrapAdmin:FullName"] ?? "",
                configuration["BootstrapAdmin:PhoneNumber"] ?? "", configuration["BootstrapAdmin:Email"],
                configuration["BootstrapAdmin:OperatorIdentifier"] ?? "");
            var errors = AdminBootstrapRules.Validate(request, "validation-only");
            if (errors.Count != 0) return Failure(errors);
            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
                return Failure(["Configure ConnectionStrings:DefaultConnection for an existing migrated SQL Server database."]);

            diagnostics.SetTag("bootstrap.stage", "PasswordAcquisition");
            var password = configuration["BootstrapAdmin:Password"];
            if (string.IsNullOrEmpty(password))
            {
                if (Console.IsInputRedirected) return Failure(["A terminal or secret-configured BootstrapAdmin:Password is required."]);
                Console.Write("Password: ");
                password = ReadPassword();
                Console.Write("Repeat password: ");
                diagnostics.SetTag("bootstrap.stage", "PasswordConfirmation");
                if (password != ReadPassword()) return Failure(["Passwords do not match."]);
            }
            diagnostics.SetTag("bootstrap.stage", "ServiceRegistration");
            builder.Services.AddFoundation(configuration);
            diagnostics.SetTag("bootstrap.stage", "HostBuild");
            await using var app = builder.Build();
            diagnostics.SetTag("bootstrap.stage", "ScopeCreation");
            await using var scope = app.Services.CreateAsyncScope();
            diagnostics.SetTag("bootstrap.stage", "BootstrapServiceResolution");
            var service = scope.ServiceProvider.GetRequiredService<IAdminBootstrapService>();
            diagnostics.SetTag("bootstrap.stage", "BootstrapServiceExecution");
            var outcome = await service.CreateAsync(request, password);
            if (!outcome.Succeeded) return Failure(outcome.Errors);
            diagnostics.SetTag("bootstrap.stage", "ResultHandling");
            Console.WriteLine("Initial Admin created: Approved and Enabled. Bootstrap history committed.");
            diagnostics.SetTag("bootstrap.stage", "ScopeAndHostDisposal");
            return 0;
        }
        catch (Exception exception)
        {
            return Fail(DescribeFailure(diagnostics.GetTagItem("bootstrap.stage") as string ?? "Unknown", exception));
        }
    }

    // Never emit Message/ToString, SQL text, configuration, request data or stack traces:
    // exception messages can embed credentials, connection strings and duplicate values.
    public static IReadOnlyList<string> DescribeFailure(string stage, Exception exception)
    {
        var details = new List<string>
        {
            $"Bootstrap failure stage: {stage}",
            "Bootstrap failed. Verify database connectivity, applied migrations and input uniqueness. No automatic retry is performed; after an uncertain commit, check whether an Admin exists before retrying."
        };
        AddException(exception, details, depth: 0);
        return details;
    }

    private static void AddException(Exception exception, List<string> details, int depth)
    {
        if (depth >= 8 || details.Count >= 48) return;
        details.Add($"Exception[{depth}]: {exception.GetType().FullName}; HResult=0x{exception.HResult:X8}");
        var origin = new StackTrace(exception, fNeedFileInfo: false).GetFrame(0)?.GetMethod();
        if (origin?.DeclaringType is { } declaringType)
            details.Add($"Origin: {declaringType.FullName}.{origin.Name}");
        if (exception is SqlException sql)
        {
            foreach (SqlError error in sql.Errors.Cast<SqlError>().Take(8))
                details.Add($"SQL error: number={error.Number}; state={error.State}; class={error.Class}; line={error.LineNumber}");
        }
        else if (exception is ArgumentException argument
            && argument.ParamName is "entities" or "entity" or "options" or "provider" or "services")
            details.Add($"Argument: {argument.ParamName}");

        // Describe only recognized framework conditions using fixed, credential-free text.
        if (exception is InvalidOperationException)
        {
            if (exception.Message.StartsWith("Unable to resolve service for type", StringComparison.Ordinal))
                details.Add("Detail: dependency injection could not resolve a required service.");
            else if (exception.Message.Contains("was not found", StringComparison.Ordinal)
                && exception.Message.StartsWith("The entity type", StringComparison.Ordinal))
                details.Add("Detail: an entity type is missing from the EF model.");
            else if (exception.Message.StartsWith("Cannot read keys", StringComparison.Ordinal))
                details.Add("Detail: terminal key input is unavailable.");
            else if (exception.Message.Contains("cannot be tracked", StringComparison.Ordinal))
                details.Add("Detail: EF rejected entity tracking.");
            else
                details.Add("Detail: unrecognized exception text withheld; use the stage, exception chain and HResult for diagnosis.");
        }
        if (exception is AggregateException aggregate)
        {
            foreach (var inner in aggregate.InnerExceptions.Take(8)) AddException(inner, details, depth + 1);
        }
        else if (exception.InnerException is { } inner) AddException(inner, details, depth + 1);
    }

    private static int Fail(IEnumerable<string> errors)
    {
        foreach (var error in errors) Console.Error.WriteLine(error);
        return 1;
    }

    private static string ReadPassword()
    {
        var value = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return value.ToString(); }
            if (key.Key == ConsoleKey.Escape) throw new OperationCanceledException();
            if (key.Key == ConsoleKey.Backspace) { if (value.Length > 0) value.Length--; }
            else if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
        }
    }
}
