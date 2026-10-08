using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class ListingLifecycleTests
{
    private static readonly BusinessActor Owner = new("owner", AccountRole.Landlord, AccountApproval.Approved, true);
    private static readonly byte[] Version = [1, 2, 3, 4, 5, 6, 7, 8];
    private static string Token => Convert.ToBase64String(Version);

    [Theory]
    [InlineData(ListingStatus.Published, OwnerListingCommand.Pause, true)]
    [InlineData(ListingStatus.Paused, OwnerListingCommand.Pause, false)]
    [InlineData(ListingStatus.Closed, OwnerListingCommand.Pause, false)]
    [InlineData(ListingStatus.Draft, OwnerListingCommand.Pause, false)]
    [InlineData(ListingStatus.Hidden, OwnerListingCommand.Pause, false)]
    [InlineData(ListingStatus.Published, OwnerListingCommand.Close, true)]
    [InlineData(ListingStatus.Paused, OwnerListingCommand.Close, true)]
    [InlineData(ListingStatus.Closed, OwnerListingCommand.Close, false)]
    [InlineData(ListingStatus.Draft, OwnerListingCommand.Close, false)]
    [InlineData(ListingStatus.Hidden, OwnerListingCommand.Close, false)]
    public void ConfirmedTransitionsRejectRepeatedAndUnsupportedCommands(ListingStatus status, OwnerListingCommand command, bool valid)
    {
        var review = ListingLifecycleRules.Review(Owner, Owner.UserId, status, command, Token, Version);
        Assert.Equal(valid, review.IsValid);
        if (!valid) Assert.Contains(review.Issues, i => i.Code == "state");
    }

    [Theory]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true, "owner")]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true, "owner")]
    [InlineData(AccountRole.Landlord, AccountApproval.PendingApproval, true, "owner")]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, false, "owner")]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, true, "other")]
    public void NoAdminBypassOrForeignOwnerOrInactiveAccount(AccountRole role, AccountApproval approval, bool enabled, string actorId)
    {
        var actor = new BusinessActor(actorId, role, approval, enabled);
        foreach (var command in Enum.GetValues<OwnerListingCommand>())
            Assert.Contains(ListingLifecycleRules.Review(actor, "owner", ListingStatus.Published, command, Token, Version).Issues,
                i => i.Kind == ValidationIssueKind.Forbidden);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bad!")]
    [InlineData("AQ==")]
    public void ReviewTokenMustHaveApprovedRowversionShape(string? token) =>
        Assert.Contains(ListingLifecycleRules.Review(Owner, "owner", ListingStatus.Published, OwnerListingCommand.Pause, token, Version).Issues,
            i => i.Kind == ValidationIssueKind.Input);

    [Fact]
    public void StaleAndAnonymousCommandsCannotTransition()
    {
        Assert.Contains(ListingLifecycleRules.Review(Owner, "owner", ListingStatus.Published, OwnerListingCommand.Close, Convert.ToBase64String(new byte[8]), Version).Issues, i => i.Code == "stale");
        Assert.Contains(ListingLifecycleRules.Review(null, "owner", ListingStatus.Published, OwnerListingCommand.Close, Token, Version).Issues, i => i.Kind == ValidationIssueKind.Forbidden);
        Assert.False(ListingLifecycleRules.Allows(ListingStatus.Published, (OwnerListingCommand)99));
    }

    [Theory]
    [InlineData(ListingStatus.Published, OwnerListingCommand.Pause, "Paused")]
    [InlineData(ListingStatus.Published, OwnerListingCommand.Close, "Closed")]
    [InlineData(ListingStatus.Paused, OwnerListingCommand.Close, "Closed")]
    public void EachTransitionHasAnActorTimestampAndPreviousAndNewState(ListingStatus previous, OwnerListingCommand command, string next)
    {
        var instant = new DateTime(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc);
        var activity = ListingLifecycleRules.Event(7, Owner.UserId, previous, command, instant);
        Assert.Equal(7, activity.ListingId);
        Assert.Equal(Owner.UserId, activity.ActorUserId);
        Assert.Equal(instant, activity.OccurredAt);
        Assert.Equal(previous.ToString(), activity.PreviousStatus);
        Assert.Equal(next, activity.NewStatus);
        Assert.Equal(next, activity.EventType);
        Assert.Null(activity.Reason); // No extra reason requirement is approved for owner pause/close.
        Assert.False(new ListingValidationService().GetPublicVisibility(new(Enum.Parse<ListingStatus>(next), ListingAvailability.Available, new(2026, 10, 5), false), new(2026, 10, 5)).IsVisible);
    }
}
