using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Accounts;

public sealed record AdminBootstrapRequest(string FullName, string PhoneNumber, string? Email, string OperatorIdentifier);

public sealed record AdminBootstrapResult(bool Succeeded, IReadOnlyList<string> Errors);

public interface IAdminBootstrapService
{
    Task<AdminBootstrapResult> CreateAsync(AdminBootstrapRequest request, string password, CancellationToken cancellationToken = default);
}

public static class AdminBootstrapRules
{
    public static IReadOnlyList<string> Validate(AdminBootstrapRequest request, string password)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 120)
            errors.Add("Full name is required and must not exceed 120 characters.");
        if (AccountIdentityRules.CanonicalPhone(request.PhoneNumber) is null)
            errors.Add("A valid international phone number beginning with + is required.");
        if (!AccountIdentityRules.ValidEmail(AccountIdentityRules.OptionalEmail(request.Email)))
            errors.Add("Email must be valid and must not exceed 256 characters when supplied.");
        if (string.IsNullOrWhiteSpace(request.OperatorIdentifier) || request.OperatorIdentifier.Length > 200)
            errors.Add("Operator identifier is required and must not exceed 200 characters.");
        if (string.IsNullOrEmpty(password)) errors.Add("Password is required.");
        return errors;
    }

    public static AdminBootstrapResult CheckInitialAdmin(bool adminExists) => adminExists
        ? new(false, ["Bootstrap refused: an Admin account already exists, regardless of approval or enabled status."])
        : new(true, []);

    public static IReadOnlyList<AccountLifecycleEvent> CreateHistory(string accountId, string operatorIdentifier, DateTime occurredAt) =>
    [
        new() { AccountUserId = accountId, EventType = "BootstrapCreated", Source = "OperatorBootstrap",
            OperatorIdentifier = operatorIdentifier.Trim(), OccurredAt = occurredAt,
            NewRole = "admin", NewApproval = "Approved", NewEnabled = true },
        new() { AccountUserId = accountId, EventType = "BootstrapApproved", Source = "OperatorBootstrap",
            OperatorIdentifier = operatorIdentifier.Trim(), OccurredAt = occurredAt,
            NewRole = "admin", NewApproval = "Approved", NewEnabled = true }
    ];
}
