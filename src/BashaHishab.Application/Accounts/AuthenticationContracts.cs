using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Accounts;

public sealed record LoginRequest(string Identifier, string Password);
public sealed record RegisterRequest(string FullName, string PhoneNumber, string? Email, string Password);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record AuthenticationResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static AuthenticationResult Success => new(true, []);
    public static AuthenticationResult Failure(params string[] errors) => new(false, errors);
}

public interface IAccountAuthenticationService
{
    Task<AuthenticationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> RegisterAsync(RegisterRequest request, AccountRole role, CancellationToken cancellationToken = default);
    Task<AuthenticationResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync();
}

// Derived from validated Identity and current storage, never model-bound from a browser.
public interface IAuthenticatedUserContext
{
    Task<BusinessActor?> GetActorAsync(CancellationToken cancellationToken = default);
}
