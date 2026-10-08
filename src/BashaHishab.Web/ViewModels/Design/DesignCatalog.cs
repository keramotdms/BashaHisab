namespace BashaHishab.Web.ViewModels.Design;

// Fictional presentation fixtures only. Never injected into application services or persistence.
public sealed record DesignPage(string Space, string Slug, string Group, string Title, string Description, string Kind)
{
    public string Url => $"/design/{Space}/{Slug}";
    public DesignHome Home => DesignCatalog.Homes[Slug switch { "listing-courtyard" => 1, "listing-green" => 2, "listing-studio" => 3, _ => 0 }];
}

public sealed record DesignHome(string Name, string Area, int Rent, int Beds, int Baths, int Size, int Floor, string Type, string Furnishing, bool Parking, string Available, bool ComingSoon, string Tone);

public static class DesignCatalog
{
    public static IReadOnlyList<DesignPage> Pages { get; } =
    [
        new("public", "home", "Explore", "A place to belong.", "Find a home. Make room for what comes next.", "home"),
        new("public", "marketplace", "Explore", "Find your kind of home.", "Thoughtfully chosen details. A clearer way to find your next place.", "marketplace"),
        new("public", "listing", "Explore", "Room for a slower morning.", "Rahman Villa · F2-A · Uttara, Dhaka", "listing"),
        new("public", "listing-courtyard", "Sample homes", "A courtyard kind of morning.", "Courtyard Flat · Dhanmondi, Dhaka", "listing"),
        new("public", "listing-green", "Sample homes", "A corner to call your own.", "Green Corner · Badda, Dhaka", "listing"),
        new("public", "listing-studio", "Sample homes", "Small space. Your own rhythm.", "Quiet Studio · Uttara, Dhaka", "listing"),
        new("public", "how-it-works", "Discover", "Less uncertainty. More clarity.", "From the first conversation to the final handover.", "guide"),
        new("public", "help", "Discover", "A little guidance goes a long way.", "Answers for the everyday questions of rental life.", "help"),
        new("public", "privacy", "Discover", "Your information has a place.", "And private documents stay private.", "privacy"),
        new("public", "terms", "Discover", "A clear understanding.", "Product terms preview — final operator terms require review before publication.", "terms"),
        new("public", "contact", "Discover", "We’re here to help.", "Find the right place to start.", "contact"),
        new("public", "login", "Account", "Welcome home.", "One account for your rental life.", "login"),
        new("public", "register", "Account", "Make yourself at home.", "Start as a Tenant or Owner. Add another capability to the same account later.", "register"),
        new("tenant", "dashboard", "Home", "A little more at home.", "Good morning, Amina. Here’s your rental day, made simpler.", "dashboard"),
        new("tenant", "rental", "My rental", "Your place, in one place.", "Rahman Villa · F2-A · Uttara", "tenancy"),
        new("tenant", "proposals", "My rental", "Your next chapter.", "Review the details before you agree. A proposal does not reserve a home.", "proposal"),
        new("tenant", "bills", "My rental", "Know what’s due.", "A clear record of your rent and charges.", "bills"),
        new("tenant", "payments", "My rental", "Every payment, accounted for.", "Submit a payment against one bill and follow its review.", "payments"),
        new("tenant", "receipt", "My rental", "A record you can keep.", "The details captured when your payment was confirmed.", "receipt"),
        new("tenant", "deposits", "My rental", "Your deposit & advance.", "Separate balances. A traceable history.", "deposits"),
        new("tenant", "maintenance", "Messages & requests", "Let’s get it sorted.", "Report a repair and follow the updates.", "maintenance"),
        new("tenant", "inquiries", "Messages & requests", "Good homes start with a conversation.", "Questions, rental interest and viewing requests, together.", "inquiries"),
        new("tenant", "saved", "Find a home", "Places you’re keeping in mind.", "Your saved homes, ready when you are.", "saved"),
        new("tenant", "searches", "Find a home", "Let the right home find you.", "Only receive matches that fit what you’re looking for.", "searches"),
        new("tenant", "notice", "My rental", "Plan your next move.", "Notice, renewal and handover stay connected to your tenancy.", "notice"),
        new("tenant", "notifications", "Account", "Your latest updates.", "Rental conversations and relevant homes. Nothing unrelated.", "notifications"),
        new("tenant", "verification", "Account", "Build trust, privately.", "Contact verification and identity review are separate steps.", "verification"),
        new("tenant", "account", "Account", "One identity. More possibilities.", "Manage your account, capabilities and preferences.", "account"),
        new("owner", "dashboard", "Overview", "Your places. A clearer perspective.", "Good morning, Farhan. A considered view of your rental day.", "dashboard"),
        new("owner", "properties", "Portfolio", "Built around your places.", "Create the building once. Manage every floor and unit beneath it.", "properties"),
        new("owner", "property", "Portfolio", "Rahman Villa", "Holding 24 · Road 7 · Uttara, Dhaka", "property"),
        new("owner", "create", "Portfolio", "Make room for your next listing.", "A guided path from property to rental offer.", "wizard"),
        new("owner", "listings", "Portfolio", "Your rental offers.", "One current offer per unit. No duplicate work.", "listings"),
        new("owner", "tenants", "Rentals", "People, not paperwork.", "Find and associate a tenant while protecting their private information.", "tenants"),
        new("owner", "tenancies", "Rentals", "A clear rental relationship.", "Proposals, current rentals and history.", "tenancies"),
        new("owner", "tenancy", "Rentals", "Rahman Villa · F2-A", "One tenancy. A shared understanding.", "tenancy"),
        new("owner", "proposals", "Rentals", "Agree on the details.", "Both parties confirm the same terms before a future tenancy reserves dates.", "proposal"),
        new("owner", "notice", "Rentals", "The next move, thoughtfully planned.", "Notice and renewal update expected availability. Handover confirms vacancy.", "notice"),
        new("owner", "bills", "Money", "A clear view of what’s due.", "Bills and outstanding balances for your rentals.", "bills"),
        new("owner", "payments", "Money", "Review with confidence.", "Confirm tenant submissions against their intended bill.", "payments"),
        new("owner", "deposits", "Money", "Deposits & advances.", "Keep each balance separate and every movement traceable.", "deposits"),
        new("owner", "payouts", "Money", "Close the loop.", "Refunds still requiring attention after handover.", "payouts"),
        new("owner", "maintenance", "Requests", "Care for the places people call home.", "A practical view of repairs and progress.", "maintenance"),
        new("owner", "inquiries", "Requests", "Keep the conversation moving.", "Rental questions and viewing requests for your listings.", "inquiries"),
        new("owner", "verification", "Account", "Trust starts here.", "Your identity and your property authorization are reviewed separately.", "verification"),
        new("owner", "notifications", "Account", "What needs your attention.", "Your rental updates, in one place.", "notifications"),
        new("owner", "account", "Account", "Your account, your way.", "One identity for owning and renting.", "account"),
        new("admin", "dashboard", "Operations", "A clear view of what matters.", "Review the work that needs a human decision.", "dashboard"),
        new("admin", "accounts", "People & trust", "Account & capability requests", "Review access without granting unrelated permissions.", "accounts"),
        new("admin", "verification", "People & trust", "Identity review", "Sensitive evidence is accessed only within an authorized review.", "verification"),
        new("admin", "ownership", "People & trust", "Property authorization", "Manual evidence review. No government-verification claim.", "ownership"),
        new("admin", "staff", "People & trust", "Staff access", "Permission-based access, controlled by Super Admin.", "staff"),
        new("admin", "listings", "Marketplace", "Listing review & moderation", "Protect the marketplace and preserve the offer’s history.", "listings"),
        new("admin", "reports", "Marketplace", "Reported listings", "Review the context before deciding what should happen.", "reports"),
        new("admin", "risk", "Marketplace", "Review flags", "Human-reviewed signals. No automated risk score.", "risk"),
        new("admin", "payments", "Money", "Payment review", "Only submissions within the reviewer’s assigned authority.", "payments"),
        new("admin", "payouts", "Money", "Refund attention", "Outstanding refundable balances, scoped to the approved warning.", "payouts"),
        new("admin", "history", "Platform", "A history you can follow.", "Actors, decisions and reasons remain traceable.", "history"),
        new("admin", "account", "Platform", "Your account", "Personal settings are separate from platform administration.", "account")
    ];

    public static IReadOnlyList<DesignHome> Homes { get; } =
    [
        new("Rahman Villa", "Uttara", 26000, 3, 2, 1350, 2, "Flat", "Unfurnished", true, "2026-12-01", true, "sage"),
        new("The Courtyard", "Dhanmondi", 32000, 2, 2, 1200, 3, "Flat", "Furnished", true, "2026-10-01", false, "sand"),
        new("Green Corner", "Badda", 18000, 2, 1, 850, 1, "Flat", "Unfurnished", false, "2026-10-01", false, "clay"),
        new("A quiet little studio", "Uttara", 15000, 0, 1, 480, 4, "Studio", "Furnished", false, "2026-11-15", true, "blue")
    ];
}
