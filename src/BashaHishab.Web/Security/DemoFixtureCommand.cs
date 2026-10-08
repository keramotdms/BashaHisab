using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Web.Security;

// Explicit acceptance-data setup. Never called during application startup.
public static class DemoFixtureCommand
{
    public static async Task<int> RunAsync(string[] arguments)
    {
        if (arguments.SequenceEqual(new[] { "--help" }))
        {
            Console.WriteLine("initialize-demo-accounts: Development-only acceptance accounts, explicitly approved by the configured existing Admin. Configure DemoFixtures:AdminUserId, OperatorIdentifier and Accounts through local secrets. No migrations or automatic accounts.");
            return 0;
        }
        if (arguments.Length != 0) return Fail("Unsupported arguments. Credentials must use local secret configuration.");
        try
        {
            var builder = WebApplication.CreateBuilder(Array.Empty<string>());
            builder.Logging.ClearProviders();
            if (!builder.Environment.IsDevelopment()) return Fail("Fixture setup requires Development.");
            var configuration = builder.Configuration;
            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection"))) return Fail("Configure the existing migrated development database connection.");
            if (!new SqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection")).InitialCatalog.EndsWith("_Development", StringComparison.Ordinal))
                return Fail("Fixture setup requires an explicitly designated _Development database.");
            var adminId = configuration["DemoFixtures:AdminUserId"];
            var operatorId = configuration["DemoFixtures:OperatorIdentifier"];
            if (string.IsNullOrWhiteSpace(adminId) || string.IsNullOrWhiteSpace(operatorId) || operatorId.Length > 200)
                return Fail("Configure an existing approving Admin and an operator identifier of at most 200 characters.");
            var accounts = new List<DemoAccountInput>();
            foreach (var item in configuration.GetSection("DemoFixtures:Accounts").GetChildren())
            {
                if (!AccountIdentityRules.TryRole(item["Role"], out var role)) return Fail("Each fixture role must be landlord or tenant.");
                accounts.Add(new(item["FullName"] ?? "", item["PhoneNumber"] ?? "", item["Email"], role, item["Password"] ?? ""));
            }
            var errors = DemoFixtureRules.Validate(accounts);
            if (errors.Count != 0) return Fail(string.Join(" ", errors));
            builder.Services.AddFoundation(configuration);
            await using var app = builder.Build();
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var admin = await db.Users.FromSqlInterpolated($"SELECT * FROM dbo.AspNetUsers WITH (HOLDLOCK) WHERE Id={adminId}").AsNoTracking().SingleOrDefaultAsync();
            if (admin is null || admin.PrimaryRole != "admin" || admin.ApprovalStatus != "Approved" || !admin.IsEnabled)
                return Fail("The configured approving Admin must exist and be Approved and Enabled.");
            foreach (var account in accounts)
            {
                var phone = AccountIdentityRules.CanonicalPhone(account.PhoneNumber)!;
                var email = AccountIdentityRules.OptionalEmail(account.Email);
                var normalized = users.NormalizeEmail(email);
                if (await db.Users.AnyAsync(u => u.PhoneNumber == phone || (normalized != null && u.NormalizedEmail == normalized)))
                    return Fail("A fixture identifier already exists. Existing accounts will not be overwritten. The setup transaction is rolled back.");
                var user = new ApplicationUser
                {
                    UserName = Guid.NewGuid().ToString("N"),
                    FullName = account.FullName,
                    PhoneNumber = phone,
                    Email = email,
                    PrimaryRole = AccountIdentityRules.RoleValue(account.Role),
                    ApprovalStatus = "Approved",
                    IsEnabled = true,
                    LockoutEnabled = true,
                    CreatedAt = DateTime.UtcNow
                };
                var result = await users.CreateAsync(user, account.Password);
                if (!result.Succeeded) return Fail("Identity fixture validation failed: " + string.Join(", ", result.Errors.Select(e => e.Code)) + ". No fixture accounts were committed.");
                foreach (var eventType in new[] { "DemoCreated", "RoleAssigned", "Approved" })
                    db.Add(new AccountLifecycleEvent
                    {
                        AccountUserId = user.Id,
                        ActorUserId = admin.Id,
                        Source = "DemoFixture",
                        OperatorIdentifier = operatorId,
                        EventType = eventType,
                        OccurredAt = DateTime.UtcNow,
                        NewRole = user.PrimaryRole,
                        NewApproval = "Approved",
                        NewEnabled = true
                    });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            Console.WriteLine($"Approved and Enabled acceptance accounts created: {accounts.Count}. Lifecycle history committed.");
            return 0;
        }
        catch (Exception)
        {
            // Identity/provider exceptions can contain identifiers or secret configuration.
            return Fail("Fixture setup failed. Check connection, migrations and identifier uniqueness. No automatic retry; verify accounts before retrying an uncertain commit.");
        }
    }
    private static int Fail(string message) { Console.Error.WriteLine(message); return 1; }
}
