using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Accounts;

public sealed record DemoAccountInput(string FullName, string PhoneNumber, string? Email, AccountRole Role, string Password);

public static class DemoFixtureRules
{
    public static IReadOnlyList<string> Validate(IReadOnlyList<DemoAccountInput> accounts)
    {
        var errors = new List<string>();
        if (accounts.Count(a => a.Role == AccountRole.Tenant) < 5 || accounts.Count(a => a.Role == AccountRole.Landlord) < 2)
            errors.Add("Provide at least five Tenants and two Landlords.");
        foreach (var account in accounts)
            errors.AddRange(AccountIdentityRules.ValidateRegistration(new(account.FullName, account.PhoneNumber, account.Email, account.Password), account.Role));
        var phones = accounts.Select(a => AccountIdentityRules.CanonicalPhone(a.PhoneNumber)).ToArray();
        if (phones.Distinct(StringComparer.Ordinal).Count() != phones.Length) errors.Add("Fixture phones must be unique.");
        var emails = accounts.Select(a => AccountIdentityRules.OptionalEmail(a.Email)).Where(e => e is not null).ToArray();
        if (emails.Distinct(StringComparer.OrdinalIgnoreCase).Count() != emails.Length) errors.Add("Fixture emails must be unique.");
        return errors.Distinct().ToArray();
    }
}
