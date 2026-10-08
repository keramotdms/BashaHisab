using BashaHishab.Application.Common;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.UnitTests;

public sealed class OwnerPropertyUnitTests
{
    private readonly PropertyUnitValidationService _validation = new();
    private static readonly BusinessActor Owner = new("owner", AccountRole.Landlord, AccountApproval.Approved, true);
    private static readonly PropertyContext Owned = new(7, "owner", false);
    private static readonly UnitRequest Unit = new(7, "A-1", 0m, null, 1, 1, null);

    [Theory]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.PendingApproval, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, false)]
    public void RoleApprovalAndEnabledStateProtectEveryOperation(AccountRole role, AccountApproval approval, bool enabled)
    {
        var actor = Owner with { Role = role, Approval = approval, IsEnabled = enabled };
        Assert.False(_validation.ValidateAccess(actor).IsValid);
        Assert.False(_validation.ValidatePropertyPage(new(), actor).IsValid);
        Assert.False(_validation.ValidateUnitPage(new(7), actor).IsValid);
        Assert.False(_validation.ValidatePropertyAccess(7, Owned, actor).IsValid);
        Assert.False(_validation.ValidateProperty(new("Home", "Address", "Area", "City"), actor).IsValid);
        Assert.False(_validation.ValidateUnit(Unit, Owned, actor).IsValid);
    }

    [Fact]
    public void AnonymousAndForeignOwnerCannotAcquireAccess()
    {
        Assert.False(_validation.ValidateAccess(null).IsValid);
        var otherOwner = Owner with { UserId = "other-owner" };
        Assert.Contains(_validation.ValidatePropertyAccess(7, Owned, otherOwner).Issues, x => x.Kind == ValidationIssueKind.Forbidden);
        Assert.Contains(_validation.ValidateUnit(Unit, Owned, otherOwner).Issues, x => x.Kind == ValidationIssueKind.Forbidden);
        Assert.False(_validation.ValidatePropertyAccess(8, Owned, Owner).IsValid);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void ListQueriesHaveBoundedSafeOffsets(int page, int size)
    {
        Assert.False(_validation.ValidatePropertyPage(new(page, size), Owner).IsValid);
        Assert.False(_validation.ValidateUnitPage(new(7, page, size), Owner).IsValid);
    }

    [Fact]
    public void ValidPagesAndParentIdsAreChecked()
    {
        Assert.True(_validation.ValidatePropertyPage(new(1, 100), Owner).IsValid);
        Assert.True(_validation.ValidateUnitPage(new(7), Owner).IsValid);
        Assert.False(_validation.ValidateUnitPage(new(0), Owner).IsValid);
    }

    [Fact]
    public void PropertyRequiredFieldsAndExactLengthsAreEnforced()
    {
        var valid = new PropertyRequest(new string('n', 120), new string('a', 255), new string('r', 100), new string('c', 100));
        Assert.True(_validation.ValidateProperty(valid, Owner).IsValid);
        Assert.False(_validation.ValidateProperty(valid with { Name = valid.Name + "x" }, Owner).IsValid);
        Assert.False(_validation.ValidateProperty(valid with { Address = valid.Address + "x" }, Owner).IsValid);
        Assert.False(_validation.ValidateProperty(valid with { Area = valid.Area + "x" }, Owner).IsValid);
        Assert.False(_validation.ValidateProperty(valid with { CityTown = valid.CityTown + "x" }, Owner).IsValid);
        Assert.False(_validation.ValidateProperty(new(" ", null, "", "\t"), Owner).IsValid);
    }

    [Fact]
    public void ZeroDefaultRentAndOptionalPositiveSizeAreSupported()
    {
        Assert.True(_validation.ValidateUnit(Unit, Owned, Owner).IsValid);
        Assert.True(_validation.ValidateUnit(Unit with { Size = int.MaxValue, Bedrooms = int.MaxValue, Bathrooms = int.MaxValue }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { Size = 0 }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { Size = -1 }, Owned, Owner).IsValid);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("0.001")]
    [InlineData("10000000000")]
    public void DefaultRentRejectsNegativeExcessPrecisionAndStorageOverflow(string amount)
    {
        var money = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
        Assert.False(_validation.ValidateUnit(Unit with { DefaultRent = money }, Owned, Owner).IsValid);
        Assert.True(_validation.ValidateUnit(Unit with { DefaultRent = 9999999999.99m }, Owned, Owner).IsValid);
    }

    [Fact]
    public void BedroomsBathroomsAndDefaultRentAreRequired()
    {
        Assert.False(_validation.ValidateUnit(Unit with { Bedrooms = null }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { Bathrooms = null }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { Bedrooms = 0 }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { Bathrooms = 0 }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { DefaultRent = null }, Owned, Owner).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Custom unit type")]
    public void OptionalPropertyTypePreservesInput(string? text)
    {
        var request = Unit with { PropertyType = text };
        Assert.True(_validation.ValidateUnit(request, Owned, Owner).IsValid);
        Assert.Equal(text, request.PropertyType);
    }

    [Fact]
    public void LabelAndTypeBoundsAndPerPropertyUniquenessAreEnforced()
    {
        Assert.True(_validation.ValidateUnit(Unit with { UnitLabel = new string('x', 30), PropertyType = new string('t', 100) }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { UnitLabel = new string('x', 31) }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { PropertyType = new string('x', 101) }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateUnit(Unit with { UnitLabel = " " }, Owned, Owner).IsValid);
        Assert.Contains(_validation.ValidateUnit(Unit, Owned with { UnitLabelAlreadyExists = true }, Owner).Issues, x => x.Code == "duplicate");
        Assert.False(_validation.ValidateUnit(Unit with { PropertyId = 8 }, Owned, Owner).IsValid);
    }

    [Fact]
    public void RequestsCannotProvideOwnerOrOccupancyAndResponsesContainNoPrivateTenantFields()
    {
        Assert.DoesNotContain(typeof(PropertyRequest).GetProperties(), x => x.Name is "LandlordId" or "OwnerId");
        Assert.DoesNotContain(typeof(UnitRequest).GetProperties(), x => x.Name is "LandlordId" or "OwnerId" or "IsOccupied");
        Assert.DoesNotContain(typeof(OwnerUnitSummary).GetProperties(), x => x.Name is "TenantId" or "TenantName" or "SecurityStamp");
    }
}
