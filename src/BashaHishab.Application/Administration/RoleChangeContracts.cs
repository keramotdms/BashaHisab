using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Administration;

public sealed record RoleChangeRequest(string AccountId, AccountRole NewRole, string? Reason, string ExpectedConcurrencyStamp);
public interface IRoleChangeService
{
    Task<ModuleResult<string>> ChangeAsync(RoleChangeRequest request, CancellationToken cancellationToken = default);
}
public static class RoleChangeRules
{
    public static ValidationResult Validate(RoleChangeRequest request, AccountRole currentRole, IReadOnlyList<string> blockers)
    {
        var rules = new Rules();
        rules.Text(request.AccountId, "AccountId", 450);
        rules.Text(request.Reason, "Reason", 500);
        rules.Text(request.ExpectedConcurrencyStamp, "ExpectedConcurrencyStamp");
        rules.Require(currentRole is AccountRole.Landlord or AccountRole.Tenant && request.NewRole is AccountRole.Landlord or AccountRole.Tenant && request.NewRole != currentRole,
            "NewRole", "transition", "Only Landlord ↔ Tenant changes are permitted.", ValidationIssueKind.BusinessRule);
        foreach (var blocker in blockers) rules.Require(false, "Dependencies", "blocked", blocker, ValidationIssueKind.BusinessRule);
        return rules.Result();
    }
}
