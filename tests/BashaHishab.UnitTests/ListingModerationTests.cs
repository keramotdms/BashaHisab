using BashaHishab.Application.Administration;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class ListingModerationTests
{
    private static readonly BusinessActor Admin = new("admin", AccountRole.Admin, AccountApproval.Approved, true);
    private static readonly byte[] Version = [1, 2, 3, 4, 5, 6, 7, 8];
    private static readonly ListingModerationRequest Request = new(Convert.ToBase64String(Version), "Review reason");
    private static ModerationEvent HideEvent => new() { ListingId = 7, Action = "Hide", PreviousStatus = "Published", NewStatus = "Hidden" };

    [Theory]
    [InlineData(ListingStatus.Draft, ListingModerationCommand.Hide, false)]
    [InlineData(ListingStatus.Published, ListingModerationCommand.Hide, true)]
    [InlineData(ListingStatus.Paused, ListingModerationCommand.Hide, true)]
    [InlineData(ListingStatus.Closed, ListingModerationCommand.Hide, false)]
    [InlineData(ListingStatus.Hidden, ListingModerationCommand.Hide, false)]
    [InlineData(ListingStatus.Draft, ListingModerationCommand.Restore, false)]
    [InlineData(ListingStatus.Published, ListingModerationCommand.Restore, false)]
    [InlineData(ListingStatus.Paused, ListingModerationCommand.Restore, false)]
    [InlineData(ListingStatus.Closed, ListingModerationCommand.Restore, false)]
    [InlineData(ListingStatus.Hidden, ListingModerationCommand.Restore, true)]
    public void CommandsDoNotBypassPublicationClosureOrRepeatModeration(ListingStatus status, ListingModerationCommand command, bool valid) =>
        Assert.Equal(valid, ListingModerationRules.Review(Admin, status, command, Request, Version, HideEvent).IsValid);

    [Theory]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Admin, AccountApproval.PendingApproval, true)]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, false)]
    public void OwnerTenantAndUnapprovedOrDisabledAdminCannotReviewOrModerate(AccountRole role, AccountApproval approval, bool enabled)
    {
        var actor = Admin with { Role = role, Approval = approval, IsEnabled = enabled };
        Assert.False(ListingModerationRules.Access(actor).IsValid);
        Assert.Contains(ListingModerationRules.Review(actor, ListingStatus.Published, ListingModerationCommand.Hide, Request, Version, null).Issues,
            i => i.Kind == ValidationIssueKind.Forbidden);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void BothHideAndRestoreRequireNonblankReason(string? reason)
    {
        Assert.False(ListingModerationRules.Review(Admin, ListingStatus.Published, ListingModerationCommand.Hide, Request with { Reason = reason }, Version, null).IsValid);
        Assert.False(ListingModerationRules.Review(Admin, ListingStatus.Hidden, ListingModerationCommand.Restore, Request with { Reason = reason }, Version, HideEvent).IsValid);
    }

    [Fact]
    public void ReasonBoundMatchesExistingSchemaAndInputIsNotRewritten()
    {
        Assert.True(ListingModerationRules.Review(Admin, ListingStatus.Published, ListingModerationCommand.Hide, Request with { Reason = new string('a', 500) }, Version, null).IsValid);
        Assert.False(ListingModerationRules.Review(Admin, ListingStatus.Published, ListingModerationCommand.Hide, Request with { Reason = new string('a', 501) }, Version, null).IsValid);
        var reason = "  Review <script>text</script>  ";
        Assert.Equal(reason, ListingModerationRules.Event(7, Admin.UserId, ListingStatus.Published, ListingModerationCommand.Hide, reason, DateTime.UtcNow).Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("bad!")]
    [InlineData("AQ==")]
    public void MalformedReviewTokensFail(string? token) =>
        Assert.Contains(ListingModerationRules.Review(Admin, ListingStatus.Published, ListingModerationCommand.Hide, Request with { ExpectedVersion = token }, Version, null).Issues,
            i => i.Kind == ValidationIssueKind.Input);

    [Fact]
    public void StaleAndAnonymousCommandsFail()
    {
        Assert.Contains(ListingModerationRules.Review(Admin, ListingStatus.Published, ListingModerationCommand.Hide, Request, new byte[8], null).Issues, i => i.Code == "stale");
        Assert.False(ListingModerationRules.Access(null).IsValid);
        Assert.False(ListingModerationRules.Allows(ListingStatus.Published, (ListingModerationCommand)99));
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("Closed")]
    [InlineData("Hidden")]
    public void RestoreCannotReviveAnUnsupportedOriginalState(string prior)
    {
        var history = HideEvent;
        history.PreviousStatus = prior;
        Assert.Contains(ListingModerationRules.Review(Admin, ListingStatus.Hidden, ListingModerationCommand.Restore, Request, Version, history).Issues, i => i.Code == "history");
    }

    [Fact]
    public void RestoreRequiresMatchingLatestHideHistory()
    {
        Assert.False(ListingModerationRules.Review(Admin, ListingStatus.Hidden, ListingModerationCommand.Restore, Request, Version, null).IsValid);
        var history = HideEvent;
        history.Action = "Restore";
        Assert.False(ListingModerationRules.Review(Admin, ListingStatus.Hidden, ListingModerationCommand.Restore, Request, Version, history).IsValid);
        history = HideEvent;
        history.PreviousStatus = "Paused";
        Assert.True(ListingModerationRules.Review(Admin, ListingStatus.Hidden, ListingModerationCommand.Restore, Request, Version, history).IsValid);
    }

    [Fact]
    public void RestoreAppendsANewEventPreservingHideAndNeverPublishes()
    {
        var instant = new DateTime(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc);
        var hidden = ListingModerationRules.Event(7, Admin.UserId, ListingStatus.Published, ListingModerationCommand.Hide, "Hide reason", instant);
        var restored = ListingModerationRules.Event(7, "other-admin", ListingStatus.Hidden, ListingModerationCommand.Restore, "Restore reason", instant.AddHours(1));
        Assert.Equal("Hide", hidden.Action);
        Assert.Equal("Published", hidden.PreviousStatus);
        Assert.Equal("Hidden", hidden.NewStatus);
        Assert.Equal("Hide reason", hidden.Reason);
        Assert.Equal("Restore", restored.Action);
        Assert.Equal("Hidden", restored.PreviousStatus);
        Assert.Equal("Paused", restored.NewStatus);
        Assert.Equal(7, restored.ListingId);
        Assert.Equal("other-admin", restored.ModeratorUserId);
        Assert.Equal(instant.AddHours(1), restored.OccurredAt);
        Assert.Null(restored.AccountUserId);
        Assert.Null(restored.PreviousEnabled);
        Assert.Null(restored.NewEnabled);
        foreach (var status in new[] { ListingStatus.Hidden, ListingStatus.Paused })
            Assert.False(new ListingValidationService().GetPublicVisibility(new(status, ListingAvailability.Available, new(2026, 10, 5), false), new(2026, 10, 5)).IsVisible);
    }
}
