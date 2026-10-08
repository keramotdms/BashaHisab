using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class ListingPublicationTests
{
    private static readonly BusinessActor Owner = new("owner", AccountRole.Landlord, AccountApproval.Approved, true);
    private static readonly ListingContext Context = new(7, "owner", ListingStatus.Draft, false, false);
    private static readonly ListingRequest Details = new(7, "Home", "Description", 15000m, ListingAvailability.Available,
        new(2026, 11, 1), [ListingAudienceType.SmallFamily]);
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 0, 1];
    private readonly ListingValidationService _validation = new();

    [Theory]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.PendingApproval, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, false)]
    public void PublicationRequiresCurrentApprovedEnabledOwner(AccountRole role, AccountApproval approval, bool enabled)
    {
        var actor = Owner with { Role = role, Approval = approval, IsEnabled = enabled };
        Assert.False(DraftRules.Access(actor).IsValid);
        Assert.Contains(_validation.ValidatePublish(Details, Context, actor).Issues, i => i.Kind == ValidationIssueKind.Forbidden);
    }

    [Fact]
    public void ForeignOwnerAndMismatchedUnitCannotPublish()
    {
        Assert.Contains(_validation.ValidatePublish(Details, Context, Owner with { UserId = "other" }).Issues, i => i.Kind == ValidationIssueKind.Forbidden);
        Assert.False(_validation.ValidatePublish(Details with { UnitId = 8 }, Context, Owner).IsValid);
        Assert.False(DraftRules.Access(null).IsValid);
    }

    [Theory]
    [InlineData(ListingStatus.Published)]
    [InlineData(ListingStatus.Paused)]
    [InlineData(ListingStatus.Closed)]
    [InlineData(ListingStatus.Hidden)]
    public void OnlyDraftTransitionIsImplementedAndRepeatIsRejected(ListingStatus status) =>
        Assert.Contains(ListingPublicationRules.Review(status, Convert.ToBase64String(Version), Version).Issues, i => i.Code == "state");

    [Fact]
    public void OccupancyAndOtherPublishedListingBlockIndependently()
    {
        Assert.Contains(_validation.ValidatePublish(Details, Context with { HasActiveTenancy = true }, Owner).Issues, i => i.Code == "occupied");
        Assert.Contains(_validation.ValidatePublish(Details, Context with { HasOtherPublishedListing = true }, Owner).Issues, i => i.Code == "published");
        Assert.True(_validation.ValidatePublish(Details, Context, Owner).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bad!")]
    [InlineData("AQ==")]
    public void PublicationRequiresValidReviewedVersion(string? token) =>
        Assert.Contains(ListingPublicationRules.Review(ListingStatus.Draft, token, Version).Issues, i => i.Kind == ValidationIssueKind.Input);

    [Fact]
    public void StaleContentOrAudienceReviewCannotPublishNewerDraft()
    {
        Assert.True(ListingPublicationRules.Review(ListingStatus.Draft, Convert.ToBase64String(Version), Version).IsValid);
        Assert.Contains(ListingPublicationRules.Review(ListingStatus.Draft, Convert.ToBase64String(new byte[8]), Version).Issues, i => i.Code == "stale");
    }

    [Fact]
    public void PublicationRevalidatesPersistedRequiredContentAndAudiences()
    {
        foreach (var input in new[] { Details with { Title = " " }, Details with { Description = null },
            Details with { AdvertisedRent = 0 }, Details with { AdvertisedRent = 0.001m },
            Details with { Audiences = [] }, Details with { Audiences = [ListingAudienceType.Bachelor, ListingAudienceType.Bachelor] },
            Details with { Audiences = [(ListingAudienceType)99] }, Details with { AvailableFrom = null } })
            Assert.False(_validation.ValidatePublish(input, Context, Owner).IsValid);
    }

    [Fact]
    public void PublicationDoesNotPretendToMakeFutureOrUnavailableListingDiscoverable()
    {
        Assert.True(_validation.ValidatePublish(Details, Context, Owner).IsValid);
        var unavailable = Details with { Availability = ListingAvailability.NotAvailable, AvailableFrom = null };
        Assert.True(_validation.ValidatePublish(unavailable, Context, Owner).IsValid);
        Assert.False(_validation.GetPublicVisibility(new(ListingStatus.Published, Details.Availability, Details.AvailableFrom, false), new(2026, 10, 5)).IsVisible);
        Assert.False(_validation.GetPublicVisibility(new(ListingStatus.Published, unavailable.Availability, null, false), new(2026, 10, 5)).IsVisible);
    }

    [Fact]
    public void PublicationEventPreservesPreviousStateAndActorAtPublicationInstant()
    {
        var instant = new DateTime(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc);
        var history = ListingPublicationRules.Event(42, Owner.UserId, instant);
        Assert.Equal(42, history.ListingId);
        Assert.Equal("Published", history.EventType);
        Assert.Equal("Draft", history.PreviousStatus);
        Assert.Equal("Published", history.NewStatus);
        Assert.Equal(Owner.UserId, history.ActorUserId);
        Assert.Equal(instant, history.OccurredAt);
        Assert.Null(history.Reason);
    }

    [Fact]
    public void PublishCommandContainsOnlyReviewToken()
    {
        Assert.Equal(new[] { "ExpectedVersion" }, typeof(PublishListingRequest).GetProperties().Select(p => p.Name));
    }
}
