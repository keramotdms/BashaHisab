using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Identity;

public sealed class AccountAuthenticationService(
    UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    BashaHishabDbContext database, IHttpContextAccessor accessor, TimeProvider clock)
    : IAccountAuthenticationService
{
    public async Task<AuthenticationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        const string failure = "Unable to sign in with the supplied credentials.";
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrEmpty(request.Password)) return AuthenticationResult.Failure(failure);
        ApplicationUser? user;
        var identifier = request.Identifier.Trim();
        if (identifier.Contains('@'))
        {
            if (!AccountIdentityRules.ValidEmail(identifier)) return AuthenticationResult.Failure(failure);
            user = await users.FindByEmailAsync(identifier);
        }
        else
        {
            var phone = AccountIdentityRules.CanonicalPhone(identifier);
            if (phone is null) return AuthenticationResult.Failure(failure);
            user = await users.Users.SingleOrDefaultAsync(x => x.PhoneNumber == phone, cancellationToken);
        }
        if (user is null) return AuthenticationResult.Failure(failure);
        // Framework owns hashing, lockout counters, credential checks and cookie issuance.
        var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? AuthenticationResult.Success : AuthenticationResult.Failure(failure);
    }

    public async Task<AuthenticationResult> RegisterAsync(RegisterRequest request, AccountRole role, CancellationToken cancellationToken = default)
    {
        var errors = AccountIdentityRules.ValidateRegistration(request, role);
        if (errors.Count != 0) return new(false, errors);
        var user = new ApplicationUser
        {
            FullName = request.FullName,
            PhoneNumber = AccountIdentityRules.CanonicalPhone(request.PhoneNumber),
            Email = AccountIdentityRules.OptionalEmail(request.Email),
            UserName = Guid.NewGuid().ToString("N"),
            PrimaryRole = AccountIdentityRules.RoleValue(role),
            ApprovalStatus = "PendingApproval",
            IsEnabled = true,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            LockoutEnabled = true
        };
        // Actual EF transaction; no simulation. Failure rolls back the account and history.
        AuthenticationResult outcome;
        await using (var transaction = await database.Database.BeginTransactionAsync(cancellationToken))
        {
            var result = await users.CreateAsync(user, request.Password);
            if (!result.Succeeded) return new AuthenticationResult(false, result.Errors.Select(x => x.Description).ToArray());
            database.AddRange(new AccountLifecycleEvent
            {
                AccountUserId = user.Id,
                ActorUserId = user.Id,
                Source = "Application",
                EventType = "Registered",
                OccurredAt = user.CreatedAt,
                NewApproval = user.ApprovalStatus,
                NewEnabled = true
            }, new AccountLifecycleEvent
            {
                AccountUserId = user.Id,
                ActorUserId = user.Id,
                Source = "Application",
                EventType = "RoleAssigned",
                OccurredAt = user.CreatedAt,
                NewRole = user.PrimaryRole
            });
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            outcome = AuthenticationResult.Success;
        }
        if (outcome.Succeeded) await signIn.SignInAsync(user, isPersistent: false);
        return outcome;
    }

    public async Task<AuthenticationResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) return AuthenticationResult.Failure("Sign in to change your password.");
        var user = await signIn.ValidateSecurityStampAsync(principal);
        if (user is null || !await signIn.CanSignInAsync(user)) return AuthenticationResult.Failure("Sign in to change your password.");
        if (string.IsNullOrEmpty(request.CurrentPassword) || string.IsNullOrEmpty(request.NewPassword))
            return AuthenticationResult.Failure("Current and new passwords are required.");
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return new(false, result.Errors.Select(x => x.Description).ToArray());
        // Identity updates the security stamp. Keep this session, invalidate previous cookies.
        await signIn.RefreshSignInAsync(user);
        return AuthenticationResult.Success;
    }

    public Task LogoutAsync() => signIn.SignOutAsync();
}
