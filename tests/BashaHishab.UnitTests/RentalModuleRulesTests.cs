using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Application.Advances;
using BashaHishab.Application.Common;
using BashaHishab.Application.Inquiries;
using BashaHishab.Application.Reports;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Tenancies;

namespace BashaHishab.UnitTests;

public sealed class RentalModuleRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void EmptyInquiryMessagesAreRejected(string? message) => Assert.False(InquiryRules.Body(message).IsValid);
    [Fact]
    public void InquiryLengthBoundaryIsEnforcedAndContentIsNotRewritten()
    {
        Assert.True(InquiryRules.Body(new string('a', 2000)).IsValid);
        Assert.False(InquiryRules.Body(new string('a', 2001)).IsValid);
        Assert.True(InquiryRules.Body("<script>encoded by the view</script>").IsValid);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000001)]
    public void UnboundedPagesAreRejected(int page) => Assert.False(ModuleRules.Page(page).IsValid);
    [Fact]
    public void VersionsRejectMalformedOrChangedState()
    {
        Assert.False(ModuleRules.Stale("not-base64", [1, 2]).IsValid);
        Assert.False(ModuleRules.Stale(Convert.ToBase64String([1, 3]), [1, 2]).IsValid);
        Assert.True(ModuleRules.Stale(Convert.ToBase64String([1, 2]), [1, 2]).IsValid);
    }
    [Fact]
    public void TenantSearchIdentifiersAreMasked()
    {
        Assert.Equal("*********1234", TenantPrivacy.Phone("+880171001234"));
        Assert.Equal("a***@example.test", TenantPrivacy.Email("alice@example.test"));
        Assert.Null(TenantPrivacy.Email(null));
    }
    [Fact]
    public void CalendarMonthUsesDhakaHalfOpenUtcInterval()
    {
        var (start, end) = ReportRules.MonthUtc(new(2026, 10, 1));
        Assert.Equal(new DateTime(2026, 9, 30, 18, 0, 0, DateTimeKind.Utc), start);
        Assert.Equal(new DateTime(2026, 10, 31, 18, 0, 0, DateTimeKind.Utc), end);
        Assert.Throws<ArgumentOutOfRangeException>(() => ReportRules.MonthUtc(new(2026, 10, 2)));
    }
    [Theory]
    [InlineData(AccountRole.Landlord, AccountRole.Tenant, true)]
    [InlineData(AccountRole.Tenant, AccountRole.Landlord, true)]
    [InlineData(AccountRole.Tenant, AccountRole.Tenant, false)]
    [InlineData(AccountRole.Admin, AccountRole.Tenant, false)]
    [InlineData(AccountRole.Landlord, AccountRole.Admin, false)]
    public void RoleTransitionsHaveNoAdminPromotionPath(AccountRole current, AccountRole next, bool allowed) =>
        Assert.Equal(allowed, RoleChangeRules.Validate(new("account", next, "Requested", "stamp"), current, []).IsValid);
    [Fact]
    public void RoleChangesRequireReasonAndNoDependencies()
    {
        Assert.False(RoleChangeRules.Validate(new("account", AccountRole.Tenant, " ", "stamp"), AccountRole.Landlord, []).IsValid);
        var result = RoleChangeRules.Validate(new("account", AccountRole.Tenant, "Requested", "stamp"), AccountRole.Landlord, ["Owned property remains."]);
        Assert.Contains(result.Issues, i => i.Code == "blocked");
    }
    [Fact]
    public void ClosedLedgerExceptionPermitsOnlyRefundsWithSufficientBalance()
    {
        var actor = new BusinessActor("owner", AccountRole.Landlord, AccountApproval.Approved, true);
        var context = new LedgerContext(new(1, 2, "tenant", "owner", TenancyStatus.Closed), 100, 200, null);
        var service = new LedgerValidationService();
        Assert.True(service.ValidatePrepaid(new(1, PrepaidEntryType.Refunded, 100, null, null, Guid.NewGuid()), context, actor).IsValid);
        Assert.True(service.ValidateDeposit(new(1, DepositEntryType.Refunded, 200, null, Guid.NewGuid()), context, actor).IsValid);
        Assert.False(service.ValidatePrepaid(new(1, PrepaidEntryType.Received, 1, null, null, Guid.NewGuid()), context, actor).IsValid);
        Assert.False(service.ValidateDeposit(new(1, DepositEntryType.Refunded, 201, null, Guid.NewGuid()), context, actor).IsValid);
        Assert.False(service.ValidatePrepaid(new(1, PrepaidEntryType.Refunded, 1, null, null, Guid.NewGuid()), context with { Tenancy = context.Tenancy with { Status = TenancyStatus.Pending } }, actor).IsValid);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    public void TenancyCreationRejectsUnsupportedBillingDays(int day) => Assert.False(TenancyCreationRules.Validate(new(1, "tenant", new(2026, 10, 1), 100, day)).IsValid);
}
