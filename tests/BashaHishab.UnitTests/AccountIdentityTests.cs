using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.UnitTests;

public sealed class AccountIdentityTests
{
    [Theory]
    [InlineData("+880 (1712) 345-678", "+8801712345678")]
    [InlineData("+14155552671", "+14155552671")]
    [InlineData("01712345678", null)]
    [InlineData("+01234", null)]
    [InlineData("+880letters", null)]
    [InlineData("+１２３４", null)]
    [InlineData("+1234567890123456", null)]
    public void InternationalPhoneInputHasOneCanonicalRepresentation(string input, string? expected) =>
        Assert.Equal(expected, AccountIdentityRules.CanonicalPhone(input));

    [Theory]
    [InlineData("admin", AccountRole.Admin)]
    [InlineData("landlord", AccountRole.Landlord)]
    [InlineData("tenant", AccountRole.Tenant)]
    public void OneStoredRoleMapsWithoutExtraRoleTables(string stored, AccountRole role)
    {
        Assert.True(AccountIdentityRules.TryRole(stored, out var actual));
        Assert.Equal(role, actual);
        Assert.Equal(stored, AccountIdentityRules.RoleValue(role));
    }

    [Theory]
    [InlineData("owner", "Approved")]
    [InlineData("Landlord", "Approved")]
    [InlineData("tenant", "Active")]
    public void UnknownRoleOrApprovalFailsClosed(string role, string approval) =>
        Assert.Null(AccountIdentityRules.MapActor("account", role, approval, true));

    [Fact]
    public void PendingCanSignInButCannotAcquireBusinessPermission()
    {
        var actor = AccountIdentityRules.MapActor("account", "landlord", "PendingApproval", true);
        Assert.True(AccountPermissions.Allows(actor, AccountPermissions.SignedIn));
        Assert.False(AccountPermissions.Allows(actor, AccountPermissions.Business));
        Assert.False(AccountPermissions.Allows(actor, AccountPermissions.Landlord));
    }

    [Fact]
    public void DisabledIsIndependentOfApprovalAndDeniesEveryPermission()
    {
        var actor = AccountIdentityRules.MapActor("account", "admin", "Approved", false);
        Assert.NotNull(actor);
        Assert.False(AccountPermissions.Allows(actor, AccountPermissions.SignedIn));
        Assert.False(AccountPermissions.Allows(actor, AccountPermissions.AccountAdministration));
    }

    [Fact]
    public void AdminHasExplicitCapabilitiesWithoutLandlordTenantOrUnknownBypass()
    {
        var actor = new BusinessActor("a", AccountRole.Admin, AccountApproval.Approved, true);
        Assert.True(AccountPermissions.Allows(actor, AccountPermissions.ListingModeration));
        Assert.True(AccountPermissions.Allows(actor, AccountPermissions.SystemCounts));
        Assert.True(AccountPermissions.Allows(actor, AccountPermissions.PaymentReview));
        Assert.False(AccountPermissions.Allows(actor, AccountPermissions.Landlord));
        Assert.False(AccountPermissions.Allows(actor, AccountPermissions.Tenant));
        Assert.False(AccountPermissions.Allows(actor, "Impersonation"));
    }

    [Theory]
    [InlineData(AccountRole.Landlord)]
    [InlineData(AccountRole.Tenant)]
    public void SelfRegistrationAllowsOptionalEmailAndOnlyApprovedPaths(AccountRole role)
    {
        var input = new RegisterRequest("User", "+8801712345678", null, "a-password");
        Assert.Empty(AccountIdentityRules.ValidateRegistration(input, role));
        Assert.NotEmpty(AccountIdentityRules.ValidateRegistration(input, AccountRole.Admin));
    }

    [Fact]
    public void RegistrationValidationDoesNotTruncateOrGuessLocalPhone()
    {
        var input = new RegisterRequest(new string('x', 121), "01712345678", "not-an-email", "");
        Assert.Equal(4, AccountIdentityRules.ValidateRegistration(input, AccountRole.Tenant).Count);
        Assert.Null(AccountIdentityRules.OptionalEmail("   "));
        Assert.Equal("User@Example.com", AccountIdentityRules.OptionalEmail(" User@Example.com "));
    }

    [Fact]
    public void AuthoritativeActorWorksWithExistingBackendValidator()
    {
        var actor = AccountIdentityRules.MapActor("owner", "landlord", "PendingApproval", true)!;
        var validator = new BashaHishab.Application.PropertyUnits.PropertyUnitValidationService();
        var result = validator.ValidateProperty(new("Property", "Address", "Area", "City"), actor);
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, x => x.Kind == BashaHishab.Application.Common.ValidationIssueKind.Forbidden);
    }
}
