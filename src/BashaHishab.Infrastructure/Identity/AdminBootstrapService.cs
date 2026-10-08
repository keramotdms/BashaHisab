using System.Data;
using System.Diagnostics;
using BashaHishab.Application.Accounts;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Identity;

public sealed class AdminBootstrapService(UserManager<ApplicationUser> users, BashaHishabDbContext database, TimeProvider clock)
    : IAdminBootstrapService
{
    // Range locking also protects the empty Admin range. Do not filter by approval/enabled state.
    public static IQueryable<ApplicationUser> InitialAdminQuery(BashaHishabDbContext database) => database.Users
        .FromSqlRaw("SELECT * FROM [AspNetUsers] WITH (UPDLOCK, HOLDLOCK) WHERE [PrimaryRole] = N'admin'");

    public async Task<AdminBootstrapResult> CreateAsync(AdminBootstrapRequest request, string password, CancellationToken cancellationToken = default)
    {
        SetDiagnosticStage("ServiceInputValidation");
        var errors = AdminBootstrapRules.Validate(request, password);
        if (errors.Count != 0) return new(false, errors);

        SetDiagnosticStage("TransactionBegin");
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        SetDiagnosticStage("InitialAdminGuard");
        var gate = AdminBootstrapRules.CheckInitialAdmin(await InitialAdminQuery(database).AnyAsync(cancellationToken));
        if (!gate.Succeeded) return gate;

        SetDiagnosticStage("IdentityUserPreparation");
        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            PhoneNumber = AccountIdentityRules.CanonicalPhone(request.PhoneNumber),
            Email = AccountIdentityRules.OptionalEmail(request.Email),
            UserName = Guid.NewGuid().ToString("N"),
            PrimaryRole = "admin",
            ApprovalStatus = "Approved",
            IsEnabled = true,
            LockoutEnabled = true,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        // The registered Identity validators and password hasher are authoritative.
        SetDiagnosticStage("IdentityUserCreation");
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            return new(false, created.Errors.Select(error => $"Identity validation failed ({error.Code}).").ToArray());
        SetDiagnosticStage("LifecycleHistoryPreparation");
        database.AddRange(AdminBootstrapRules.CreateHistory(user.Id, request.OperatorIdentifier, user.CreatedAt));
        SetDiagnosticStage("LifecycleHistoryPersistence");
        await database.SaveChangesAsync(cancellationToken);
        SetDiagnosticStage("TransactionCommit");
        await transaction.CommitAsync(cancellationToken);
        SetDiagnosticStage("TransactionDisposal");
        return new(true, []);
    }

    private static void SetDiagnosticStage(string stage)
    {
        if (Activity.Current is { OperationName: "AdminBootstrap" } diagnostics)
            diagnostics.SetTag("bootstrap.stage", stage);
    }
}
