using System.Net.Mail;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Accounts;

public static class AccountIdentityRules
{
    public static bool TryRole(string? value, out AccountRole role)
    {
        role = value switch { "admin" => AccountRole.Admin, "landlord" => AccountRole.Landlord, _ => AccountRole.Tenant };
        return value is "admin" or "landlord" or "tenant";
    }

    public static string RoleValue(AccountRole role) => role switch
    {
        AccountRole.Admin => "admin",
        AccountRole.Landlord => "landlord",
        AccountRole.Tenant => "tenant",
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    public static BusinessActor? MapActor(string id, string role, string approval, bool enabled)
    {
        if (string.IsNullOrWhiteSpace(id) || !TryRole(role, out var mappedRole) || approval is not ("PendingApproval" or "Approved"))
            return null;
        return new(id, mappedRole, approval == "Approved" ? AccountApproval.Approved : AccountApproval.PendingApproval, enabled);
    }

    // Explicit international input only: do not guess a local country prefix.
    public static string? CanonicalPhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var candidate = new string(value.Trim().Where(c => c is not (' ' or '-' or '(' or ')')).ToArray());
        if (candidate.Length is < 3 or > 16 || candidate[0] != '+' || candidate[1] is < '1' or > '9'
            || candidate.Skip(1).Any(c => c is < '0' or > '9')) return null;
        return candidate;
    }

    public static string? OptionalEmail(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    public static bool ValidEmail(string? value) => value is null || (value.Length <= 256
        && MailAddress.TryCreate(value, out var address) && address.Address == value && !value.Any(char.IsWhiteSpace));

    public static IReadOnlyList<string> ValidateRegistration(RegisterRequest request, AccountRole role)
    {
        var errors = new List<string>();
        if (role is not (AccountRole.Landlord or AccountRole.Tenant)) errors.Add("Only Landlord and Tenant self-registration is supported.");
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 120) errors.Add("Full name is required and must not exceed 120 characters.");
        if (CanonicalPhone(request.PhoneNumber) is null) errors.Add("Enter an international phone number beginning with +.");
        if (!ValidEmail(OptionalEmail(request.Email))) errors.Add("Enter a valid email address of at most 256 characters.");
        if (string.IsNullOrEmpty(request.Password)) errors.Add("Password is required.");
        return errors;
    }
}
