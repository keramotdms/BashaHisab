using BashaHishab.Application.Common;

namespace BashaHishab.Application.Accounts;

public sealed record TenantSearchItem(string Id, string FullName, string MaskedPhone, string? MaskedEmail);
public sealed record CreateTenantRequest(string FullName, string PhoneNumber, string? Email);
public sealed record TenantSetupRequest(string AccountId, string Token, string Password);
public sealed record TenantCreated(string Id, string InvitationStatus);
public interface ITenantOnboardingService
{
    Task<ModuleResult<ModulePage<TenantSearchItem>>> SearchAsync(string? query, int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<TenantCreated>> CreateAsync(CreateTenantRequest request, CancellationToken cancellationToken = default);
    Task<ModuleResult<string>> SendInvitationAsync(string accountId, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> CompleteSetupAsync(TenantSetupRequest request, CancellationToken cancellationToken = default);
}
// The only recipient of a setup token is an approved delivery adapter, never a landlord response.
public interface ITenantInvitationDelivery
{
    bool IsConfigured { get; }
    Task SendAsync(string recipientEmail, Uri setupLink, CancellationToken cancellationToken);
}
public static class TenantPrivacy
{
    public static string Phone(string value) => value.Length <= 4 ? new string('*', value.Length) : new string('*', value.Length - 4) + value[^4..];
    public static string? Email(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        var at = value.IndexOf('@');
        if (at < 1) return "***";
        return value[0] + "***" + value[at..];
    }
}
