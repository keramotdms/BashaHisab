using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class DraftListingTests
{
    private static readonly BusinessActor Owner = new("owner", AccountRole.Landlord, AccountApproval.Approved, true);
    private static readonly ListingContext Owned = new(7, "owner", ListingStatus.Draft, false, false);
    private static readonly ListingRequest Valid = new(7, "Home", "Description", 18000m, ListingAvailability.Available,
        new(2026, 10, 6), [ListingAudienceType.Bachelor]);
    private readonly ListingValidationService _validation = new();
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 0, 1];

    [Theory]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.PendingApproval, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, false)]
    public void OnlyApprovedEnabledLandlordCanManageDrafts(AccountRole role, AccountApproval approval, bool enabled)
    {
        var actor = Owner with { Role = role, Approval = approval, IsEnabled = enabled };
        Assert.Contains(DraftRules.Access(actor).Issues, i => i.Kind == ValidationIssueKind.Forbidden);
        Assert.False(_validation.ValidateDetails(Valid, Owned, actor).IsValid);
    }

    [Fact]
    public void AnonymousAndForeignOwnerAreRejected()
    {
        Assert.False(DraftRules.Access(null).IsValid);
        Assert.Contains(_validation.ValidateDetails(Valid, Owned, Owner with { UserId = "another" }).Issues,
            i => i.Kind == ValidationIssueKind.Forbidden);
        Assert.False(_validation.ValidateDetails(Valid with { UnitId = 8 }, Owned, Owner).IsValid);
    }

    [Fact]
    public void CreationRequiresVacancyButDoesNotReserveOrPublish()
    {
        Assert.True(DraftRules.Create(Owned).IsValid);
        Assert.False(DraftRules.Create(Owned with { HasActiveTenancy = true }).IsValid);
        var plan = DraftRules.Creation(Owner, new DateTime(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc));
        Assert.Equal("Created", plan.Activity.EventType);
        Assert.Equal("Draft", plan.Activity.NewStatus);
        Assert.Null(plan.Activity.PreviousStatus);
        Assert.Equal(Owner.UserId, plan.Activity.ActorUserId);
        Assert.Equal(DateTimeKind.Utc, plan.Activity.OccurredAt.Kind);
    }

    [Theory]
    [InlineData(ListingStatus.Published)]
    [InlineData(ListingStatus.Paused)]
    [InlineData(ListingStatus.Hidden)]
    [InlineData(ListingStatus.Closed)]
    public void DraftUpdateCannotChangeOtherLifecycleStates(ListingStatus status) =>
        Assert.Contains(DraftRules.Update(status, Convert.ToBase64String(Version), Version).Issues, i => i.Code == "state");

    [Fact]
    public void ReviewVersionPreventsStaleUpdatesIncludingAudienceOnlyEdits()
    {
        Assert.True(DraftRules.Update(ListingStatus.Draft, Convert.ToBase64String(Version), Version).IsValid);
        Assert.Contains(DraftRules.Update(ListingStatus.Draft, Convert.ToBase64String(new byte[8]), Version).Issues, i => i.Code == "stale");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bad!")]
    [InlineData("AQ==")]
    public void MissingOrMalformedReviewTokenIsRejected(string? version) =>
        Assert.False(DraftRules.Update(ListingStatus.Draft, version, Version).IsValid);

    [Fact]
    public void RequiredContentAndTitleStorageBoundApplyEvenToDraft()
    {
        Assert.False(_validation.ValidateDetails(Valid with { Title = " " }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateDetails(Valid with { Description = null }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateDetails(Valid with { Title = new string('x', 201) }, Owned, Owner).IsValid);
        Assert.True(_validation.ValidateDetails(Valid with { Title = new string('x', 200), Description = new string('x', 20000) }, Owned, Owner).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.001)]
    [InlineData(10000000000)]
    public void RentMustBePositiveAndFitConfirmedPrecisionAndStorage(double amount) =>
        Assert.False(_validation.ValidateDetails(Valid with { AdvertisedRent = (decimal)amount }, Owned, Owner).IsValid);

    [Fact]
    public void EveryDraftNeedsDistinctApprovedAudiences()
    {
        Assert.False(_validation.ValidateDetails(Valid with { Audiences = [] }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateDetails(Valid with { Audiences = null }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateDetails(Valid with { Audiences = [ListingAudienceType.Bachelor, ListingAudienceType.Bachelor] }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateDetails(Valid with { Audiences = [(ListingAudienceType)99] }, Owned, Owner).IsValid);
        Assert.True(_validation.ValidateDetails(Valid with { Audiences = Enum.GetValues<ListingAudienceType>() }, Owned, Owner).IsValid);
    }

    [Fact]
    public void AvailableRequiresDateAndNotAvailableCanRetainIt()
    {
        Assert.False(_validation.ValidateDetails(Valid with { AvailableFrom = null }, Owned, Owner).IsValid);
        Assert.True(_validation.ValidateDetails(Valid with { Availability = ListingAvailability.NotAvailable, AvailableFrom = null }, Owned, Owner).IsValid);
        Assert.True(_validation.ValidateDetails(Valid with { Availability = ListingAvailability.NotAvailable }, Owned, Owner).IsValid);
        Assert.False(_validation.ValidateDetails(Valid with { Availability = (ListingAvailability)99 }, Owned, Owner).IsValid);
        Assert.False(_validation.GetPublicVisibility(new(ListingStatus.Draft, ListingAvailability.Available, new(2000, 1, 1), false), new(2026, 10, 5)).IsVisible);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void QueriesRejectInvalidAndOverflowingPages(int page, int size) => Assert.False(DraftRules.Page(new(page, size)).IsValid);

    [Fact]
    public void UpdateRequestCannotReassignUnitOrOwnerOrPublish()
    {
        var fields = typeof(DraftUpdateRequest).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain("UnitId", fields);
        Assert.DoesNotContain("OwnerId", fields);
        Assert.DoesNotContain("Status", fields);
        Assert.DoesNotContain("PublishedAt", fields);
        Assert.True(DraftRules.Page(new()).IsValid);
        Assert.True(DraftRules.Access(Owner).IsValid);
    }
}
