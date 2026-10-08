using BashaHishab.Application.Administration;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class SystemOverviewTests
{
    [Theory]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, true, false)]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true, false)]
    [InlineData(AccountRole.Admin, AccountApproval.PendingApproval, true, false)]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, false, false)]
    public void OverviewRequiresCurrentApprovedEnabledAdmin(AccountRole role, AccountApproval approval, bool enabled, bool allowed)
    {
        var result = SystemOverviewRules.Access(new("actor", role, approval, enabled));
        Assert.Equal(allowed, result.IsValid);
        if (!allowed) Assert.Contains(result.Issues, i => i.Kind == ValidationIssueKind.Forbidden);
    }

    [Fact]
    public void AnonymousBlankAndInvalidActorsAreDenied()
    {
        Assert.False(SystemOverviewRules.Access(null).IsValid);
        Assert.False(SystemOverviewRules.Access(new("", AccountRole.Admin, AccountApproval.Approved, true)).IsValid);
        Assert.False(SystemOverviewRules.Access(new("actor", (AccountRole)99, AccountApproval.Approved, true)).IsValid);
        Assert.False(SystemOverviewRules.Access(new("actor", AccountRole.Admin, (AccountApproval)99, true)).IsValid);
    }

    [Fact]
    public void OverviewContractContainsOnlyCountsAndNoPrivateRecords()
    {
        Assert.Equal(new[] { "Accounts", "Properties", "Units", "Listings", "ListingImages" }, typeof(AdminSystemOverview).GetProperties().Select(p => p.Name));
        Assert.All(typeof(AccountCounts).GetProperties(), p => Assert.Equal(typeof(long), p.PropertyType));
        Assert.All(typeof(ListingCounts).GetProperties(), p => Assert.Equal(typeof(long), p.PropertyType));
        Assert.Equal(new[] { "Total", "Admin", "Landlord", "Tenant", "PendingApproval", "Approved", "Enabled", "Disabled" },
            typeof(AccountCounts).GetProperties().Select(p => p.Name));
        Assert.Equal(Enum.GetNames<ListingStatus>().Order(), typeof(ListingCounts).GetProperties().Where(p => p.Name != "Total").Select(p => p.Name).Order());
        Assert.Equal(new[] { "GetAsync" }, typeof(ISystemOverviewService).GetMethods().Select(m => m.Name));
    }
}
