using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Web.ViewModels.Accounts;

// Presentation only. Endpoint and service policies remain authoritative.
public static class WorkspacePresentation
{
    public sealed record Link(string Label, string Href, string Icon);
    public sealed record Group(string Label, IReadOnlyList<Link> Links);

    private static readonly string[] WorkspacePaths =
    ["/dashboard", "/owner", "/admin", "/tenancies", "/bills", "/payments", "/ledgers",
        "/maintenance", "/inquiries", "/agreements", "/payout-warnings", "/account/status", "/account/change-password"];

    public static bool Matches(string path, string route) =>
        path.Equals(route, StringComparison.OrdinalIgnoreCase) || path.StartsWith(route + "/", StringComparison.OrdinalIgnoreCase);

    public static bool UsesWorkspace(BusinessActor? actor, string path) =>
        AccountPermissions.Allows(actor, AccountPermissions.SignedIn) && WorkspacePaths.Any(route => Matches(path, route));

    public static string Name(BusinessActor? actor) => actor?.Role switch
    {
        AccountRole.Landlord => "Owner",
        AccountRole.Tenant => "Tenant",
        AccountRole.Admin => "Admin",
        _ => "Account"
    };

    public static IReadOnlyList<Group> Groups(BusinessActor? actor)
    {
        if (!AccountPermissions.Allows(actor, AccountPermissions.SignedIn)) return [];
        var groups = new List<Group>();
        if (AccountPermissions.Allows(actor, AccountPermissions.SystemCounts))
            groups.Add(new("Overview", [new("System overview", "/admin/overview", "grid")]));
        else
            groups.Add(new("Overview", [new(actor?.Role == AccountRole.Tenant ? "Home" : "Daily dashboard", "/dashboard", "grid")]));
        var operations = new List<Link>();
        if (AccountPermissions.Allows(actor, AccountPermissions.AccountAdministration))
            operations.Add(new("Manage accounts", "/admin/accounts", "users"));
        if (AccountPermissions.Allows(actor, AccountPermissions.ListingModeration))
            operations.Add(new("Moderate listings", "/admin/listings", "shield"));
        if (AccountPermissions.Allows(actor, AccountPermissions.AccountAdministration))
        {
            operations.Add(new("Owner-payment review", "/payments", "file"));
            operations.Add(new("Payout attention", "/payout-warnings", "file"));
        }
        if (operations.Count > 0) groups.Add(new("Operations", operations));
        if (AccountPermissions.Allows(actor, AccountPermissions.Landlord))
        {
            groups.Add(new("Portfolio", [new("Properties & units", "/owner/properties", "building"),
                new("My listings", "/owner/listings", "home"), new("Draft listings", "/owner/listings/drafts", "file"),
                new("Listing photos", "/owner/listing-images", "image")]));
            groups.Add(new("Rentals", [new("Tenants", "/owner/tenants", "users"), new("Tenancies", "/tenancies", "building")]));
            groups.Add(new("Money", [new("Bills & balances", "/bills", "file"), new("Payments & receipts", "/payments", "file"),
                new("Monthly collections", "/owner/collections", "file"), new("Payout attention", "/payout-warnings", "file")]));
            groups.Add(new("Requests", [new("Rental inquiries", "/inquiries", "users"), new("Maintenance", "/maintenance", "home")]));
        }
        if (AccountPermissions.Allows(actor, AccountPermissions.Tenant))
        {
            groups.Add(new("Find a home", [new("Find a rental", "/listings", "search")]));
            groups.Add(new("My rental", [new("Tenancy & deposit history", "/tenancies", "building"), new("Bills & balances", "/bills", "file"),
                new("Payments & receipts", "/payments", "file")]));
            groups.Add(new("Messages & requests", [new("Rental inquiries", "/inquiries", "users"), new("Repairs & maintenance", "/maintenance", "home")]));
        }
        groups.Add(new("Account", [new("Account settings", "/account/status", "users"), new("Change password", "/account/change-password", "key")]));
        return groups;
    }

    public static string? ActiveHref(BusinessActor? actor, string path)
    {
        if (Matches(path, "/ledgers") || Matches(path, "/agreements")) return "/tenancies";
        return Groups(actor).SelectMany(group => group.Links).Where(link => Matches(path, link.Href))
            .OrderByDescending(link => link.Href.Length).Select(link => link.Href).FirstOrDefault();
    }
}
