using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Accounts;

public static class AccountPermissions
{
    public const string SignedIn = "Account.SignedIn";
    public const string Business = "Account.ApprovedBusiness";
    public const string Landlord = "Account.Landlord";
    public const string Tenant = "Account.Tenant";
    public const string AccountAdministration = "Admin.AccountAdministration";
    public const string ListingModeration = "Admin.ListingModeration";
    public const string SystemCounts = "Admin.SystemCounts";
    // This permits role entry only; payment validator must establish the narrow exception.
    public const string PaymentReview = "Payment.Review";

    public static bool Allows(BusinessActor? actor, string permission)
    {
        if (actor is null || !actor.IsEnabled || !Enum.IsDefined(actor.Role) || !Enum.IsDefined(actor.Approval)) return false;
        if (permission == SignedIn) return true;
        if (actor.Approval != AccountApproval.Approved) return false;
        return permission switch
        {
            Business => true,
            Landlord => actor.Role == AccountRole.Landlord,
            Tenant => actor.Role == AccountRole.Tenant,
            AccountAdministration or ListingModeration or SystemCounts => actor.Role == AccountRole.Admin,
            PaymentReview => actor.Role is AccountRole.Landlord or AccountRole.Admin,
            _ => false
        };
    }
}
