using System.Data;
using System.Text;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BashaHishab.Infrastructure.Identity;

public sealed class TenantOnboardingService(BashaHishabDbContext database, UserManager<ApplicationUser> users,
    TenancyScope scope, ITenantInvitationDelivery delivery, IConfiguration configuration) : ITenantOnboardingService
{
    public async Task<ModuleResult<ModulePage<TenantSearchItem>>> SearchAsync(string? query, int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<ModulePage<TenantSearchItem>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<TenantSearchItem>>.Failure(check);
        var text = query?.Trim();
        if (string.IsNullOrEmpty(text)) return ModuleResult<ModulePage<TenantSearchItem>>.Success(new([], 0, page));
        if (text.Length > 256) return ModuleResult<ModulePage<TenantSearchItem>>.Failure(ModuleRules.Error("Query", "length", "Search must not exceed 256 characters."));
        var normalizedEmail = users.NormalizeEmail(text);
        var phone = AccountIdentityRules.CanonicalPhone(text);
        // Identifier queries are exact; name queries are escaped/parameterized EF Contains.
        var rows = database.Users.AsNoTracking().Where(u => u.PrimaryRole == "tenant" &&
            (u.FullName.Contains(text) || (phone != null && u.PhoneNumber == phone) || (text.Contains('@') && u.NormalizedEmail == normalizedEmail)));
        var total = await rows.LongCountAsync(cancellationToken);
        var items = await rows.OrderBy(u => u.FullName).ThenBy(u => u.Id).Skip((page - 1) * 25).Take(25)
            .Select(u => new { u.Id, u.FullName, u.PhoneNumber, u.Email }).ToListAsync(cancellationToken);
        return ModuleResult<ModulePage<TenantSearchItem>>.Success(new(items.Select(u => new TenantSearchItem(u.Id, u.FullName, TenantPrivacy.Phone(u.PhoneNumber!), TenantPrivacy.Email(u.Email))).ToList(), total, page));
    }
    public async Task<ModuleResult<TenantCreated>> CreateAsync(CreateTenantRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<TenantCreated>.Failure(TenancyScope.Forbidden);
        var issues = new List<ValidationIssue>();
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 120) issues.Add(new("FullName", "name", "A name of at most 120 characters is required.", ValidationIssueKind.Input));
        var phone = AccountIdentityRules.CanonicalPhone(request.PhoneNumber);
        var email = AccountIdentityRules.OptionalEmail(request.Email);
        if (phone is null) issues.Add(new("PhoneNumber", "phone", "An international phone number beginning with + is required.", ValidationIssueKind.Input));
        if (!AccountIdentityRules.ValidEmail(email)) issues.Add(new("Email", "email", "Provide a valid email when present.", ValidationIssueKind.Input));
        if (issues.Count > 0) return ModuleResult<TenantCreated>.Failure(new(issues));
        await using (var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken))
        {
            actor = await scope.ActorAsync(cancellationToken);
            if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<TenantCreated>.Failure(TenancyScope.Forbidden);
            var normalized = users.NormalizeEmail(email);
            if (await database.Users.AnyAsync(u => u.PhoneNumber == phone || (normalized != null && u.NormalizedEmail == normalized), cancellationToken))
                return ModuleResult<TenantCreated>.Failure(ModuleRules.Error("Account", "existing", "This identifier is already registered. Search for the existing Tenant instead; its credentials are not changed.", ValidationIssueKind.BusinessRule));
            var user = new ApplicationUser
            {
                FullName = request.FullName,
                PhoneNumber = phone,
                Email = email,
                UserName = Guid.NewGuid().ToString("N"),
                PrimaryRole = "tenant",
                ApprovalStatus = "PendingApproval",
                IsEnabled = true,
                CreatedAt = scope.Now,
                LockoutEnabled = true
            };
            var result = await users.CreateAsync(user); // Deliberately no password supplied by the landlord.
            if (!result.Succeeded) return ModuleResult<TenantCreated>.Failure(new(result.Errors.Select(e => new ValidationIssue("Account", e.Code, e.Description, ValidationIssueKind.Input)).ToList()));
            var marked = await users.SetAuthenticationTokenAsync(user, "BashaHishab.Setup", "InvitationState", "Pending");
            if (!marked.Succeeded) throw new InvalidOperationException("Tenant invitation state could not be persisted.");
            database.AddRange(new AccountLifecycleEvent { AccountUserId = user.Id, ActorUserId = actor.UserId, Source = "Application", EventType = "CreatedByLandlord", OccurredAt = scope.Now, NewRole = "tenant", NewApproval = "PendingApproval", NewEnabled = true },
                new AccountLifecycleEvent { AccountUserId = user.Id, ActorUserId = actor.UserId, Source = "Application", EventType = "RoleAssigned", OccurredAt = scope.Now, NewRole = "tenant" });
            await database.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ModuleResult<TenantCreated>.Success(new(user.Id, "Pending email invitation"));
        }
    }
    public async Task<ModuleResult<string>> SendInvitationAsync(string accountId, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<string>.Failure(TenancyScope.Forbidden);
        var createdByActor = await database.Set<AccountLifecycleEvent>().AnyAsync(e => e.AccountUserId == accountId && e.EventType == "CreatedByLandlord" && e.ActorUserId == actor.UserId, cancellationToken);
        if (!createdByActor) return ModuleResult<string>.Missing();
        var user = await users.FindByIdAsync(accountId);
        if (user is null || user.PrimaryRole != "tenant" || !user.IsEnabled || await users.HasPasswordAsync(user)) return ModuleResult<string>.Missing();
        if (!delivery.IsConfigured) return ModuleResult<string>.Success("Pending: email delivery is not configured. No setup token was generated or disclosed.");
        if (string.IsNullOrWhiteSpace(user.Email)) return ModuleResult<string>.Success("Pending: an email address is needed for email invitation delivery. No setup token was generated.");
        if (!Uri.TryCreate(configuration["TenantInvitations:PublicOrigin"], UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(origin.Query) || !string.IsNullOrEmpty(origin.Fragment))
            return ModuleResult<string>.Failure(ModuleRules.Error("Configuration", "origin", "Configure a trusted HTTPS invitation origin before delivery."));
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = new Uri(origin, "/account/tenant-setup?accountId=" + Uri.EscapeDataString(user.Id) + "&token=" + encoded);
        try { await delivery.SendAsync(user.Email!, link, cancellationToken); }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // Provider errors may embed recipients/URLs; never propagate token-bearing details to logs or responses.
            return ModuleResult<string>.Failure(ModuleRules.Error("Invitation", "delivery", "Email delivery could not be completed. The invitation is not marked sent."));
        }
        var result = await users.SetAuthenticationTokenAsync(user, "BashaHishab.Setup", "InvitationState", "Sent");
        if (!result.Succeeded) throw new InvalidOperationException("Invitation delivery state could not be persisted.");
        return ModuleResult<string>.Success("Invitation delivery was accepted by the configured provider.");
    }
    public async Task<AuthenticationResult> CompleteSetupAsync(TenantSetupRequest request, CancellationToken cancellationToken = default)
    {
        const string failure = "This setup link cannot be used. Request a new invitation.";
        if (string.IsNullOrWhiteSpace(request.AccountId) || string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrEmpty(request.Password)) return AuthenticationResult.Failure(failure);
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token)); }
        catch (FormatException) { return AuthenticationResult.Failure(failure); }
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await database.Users.FromSqlInterpolated($"SELECT * FROM dbo.AspNetUsers WITH (UPDLOCK,HOLDLOCK) WHERE Id={request.AccountId}").SingleOrDefaultAsync(cancellationToken);
        if (user is null || user.PrimaryRole != "tenant" || !user.IsEnabled || await users.HasPasswordAsync(user)) return AuthenticationResult.Failure(failure);
        var result = await users.ResetPasswordAsync(user, token, request.Password);
        if (!result.Succeeded) return AuthenticationResult.Failure(failure);
        var removed = await users.RemoveAuthenticationTokenAsync(user, "BashaHishab.Setup", "InvitationState");
        if (!removed.Succeeded) throw new InvalidOperationException("Tenant setup state could not be completed.");
        await tx.CommitAsync(cancellationToken);
        // Identity changes the security stamp; the old time-limited token cannot set a second password.
        return AuthenticationResult.Success;
    }
}
