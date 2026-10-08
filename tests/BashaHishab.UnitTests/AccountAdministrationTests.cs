using BashaHishab.Application.Administration;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.UnitTests;

public sealed class AccountAdministrationTests
{
    private readonly AccountAdministrationValidationService _service = new();
    private static readonly BusinessActor Admin = new("admin", AccountRole.Admin, AccountApproval.Approved, true);
    private static readonly AccountStateContext Pending = new("target", AccountRole.Landlord, AccountApproval.PendingApproval, true, "version1");
    private static readonly DateTimeOffset At = new(2026, 10, 5, 12, 0, 0, TimeSpan.FromHours(6));

    [Theory]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, true)]
    [InlineData(AccountRole.Admin, AccountApproval.PendingApproval, true)]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, false)]
    public void OnlyApprovedEnabledAdminCanReadAndChangeAccounts(AccountRole role, AccountApproval approval, bool enabled)
    {
        var actor = new BusinessActor("actor", role, approval, enabled);
        Assert.False(_service.ValidateList(new(), actor).IsValid);
        Assert.False(_service.ValidateHistory(new("target"), actor).IsValid);
        var plan = _service.PlanApproval(new("target", "version1"), Pending, actor, At);
        Assert.Null(plan.History);
        Assert.Contains(plan.Validation.Issues, x => x.Kind == ValidationIssueKind.Forbidden);
        Assert.Null(_service.PlanEnabled(new("target", "version1", "Reason"), false, Pending, actor, At).History);
    }

    [Fact]
    public void AnonymousAndUnknownRolesAreDenied()
    {
        Assert.False(_service.ValidateAccess(null).IsValid);
        Assert.False(_service.ValidateAccess(Admin with { Role = (AccountRole)100 }).IsValid);
    }

    [Theory]
    [InlineData(AccountRole.Landlord)]
    [InlineData(AccountRole.Tenant)]
    [InlineData(AccountRole.Admin)]
    public void ApprovalConfirmsExistingRoleAndCreatesAttributableUtcEvent(AccountRole role)
    {
        var target = Pending with { Role = role };
        var plan = _service.PlanApproval(new("target", "version1"), target, Admin, At);
        Assert.True(plan.Validation.IsValid);
        Assert.Equal(AccountApproval.Approved, plan.Approval);
        var history = Assert.IsType<AccountLifecycleEvent>(plan.History);
        Assert.Equal("Approved", history.EventType);
        Assert.Equal("admin", history.ActorUserId);
        Assert.Equal("target", history.AccountUserId);
        Assert.Equal("Application", history.Source);
        Assert.Equal(At.UtcDateTime, history.OccurredAt);
        Assert.Equal(DateTimeKind.Utc, history.OccurredAt.Kind);
        Assert.Equal("PendingApproval", history.PreviousApproval);
        Assert.Equal("Approved", history.NewApproval);
        Assert.Equal(history.PreviousRole, history.NewRole);
        Assert.Null(history.Reason);
        Assert.Null(plan.Moderation);
        Assert.Equal(AccountApproval.PendingApproval, target.Approval); // Input is not mutated.
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ApprovalPreservesEnabledState(bool enabled)
    {
        var plan = _service.PlanApproval(new("target", "version1"), Pending with { IsEnabled = enabled }, Admin, At);
        Assert.Equal(enabled, plan.IsEnabled);
        Assert.Equal(enabled, plan.History!.PreviousEnabled);
        Assert.Equal(enabled, plan.History.NewEnabled);
    }

    [Theory]
    [InlineData(AccountApproval.PendingApproval)]
    [InlineData(AccountApproval.Approved)]
    public void EnableDisablePreservesApprovalAndRole(AccountApproval approval)
    {
        var target = Pending with { Approval = approval };
        var disabled = _service.PlanEnabled(new("target", "version1", "Support request"), false, target, Admin, At);
        Assert.True(disabled.Validation.IsValid);
        Assert.Equal(approval, disabled.Approval);
        Assert.False(disabled.IsEnabled);
        Assert.Equal("Disabled", disabled.History!.EventType);
        Assert.True(disabled.History.PreviousEnabled);
        Assert.False(disabled.History.NewEnabled);
        Assert.Equal("Support request", disabled.History.Reason);
        Assert.NotNull(disabled.Moderation);
        Assert.Equal("Disable", disabled.Moderation.Action);
        Assert.Equal("target", disabled.Moderation.AccountUserId);
        Assert.Equal("admin", disabled.Moderation.ModeratorUserId);
        Assert.Equal("Support request", disabled.Moderation.Reason);
        Assert.Equal(disabled.History.OccurredAt, disabled.Moderation.OccurredAt);
        Assert.True(disabled.Moderation.PreviousEnabled);
        Assert.False(disabled.Moderation.NewEnabled);
        Assert.Null(disabled.Moderation.ListingId);
        Assert.Null(disabled.Moderation.PreviousStatus);
        Assert.Null(disabled.Moderation.NewStatus);
        var enabled = _service.PlanEnabled(new("target", "version2", "Restored access"), true,
            target with { IsEnabled = false, ConcurrencyStamp = "version2" }, Admin, At.AddHours(1));
        Assert.True(enabled.Validation.IsValid);
        Assert.Equal(approval, enabled.Approval);
        Assert.Equal("Enabled", enabled.History!.EventType);
        Assert.Equal("Enable", enabled.Moderation!.Action);
        Assert.NotSame(disabled.Moderation, enabled.Moderation);
        Assert.Equal(enabled.History.PreviousRole, enabled.History.NewRole);
        Assert.NotSame(disabled.History, enabled.History);
        Assert.Equal("Disabled", disabled.History.EventType); // Later plan leaves the previous event intact.
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BothEnableAndDisableRequireNonblankReason(string? reason)
    {
        Assert.Null(_service.PlanEnabled(new("target", "version1", reason), false, Pending, Admin, At).History);
        Assert.Null(_service.PlanEnabled(new("target", "version1", reason), true, Pending with { IsEnabled = false }, Admin, At).History);
    }

    [Fact]
    public void ReasonMaximumIsExactAndInputIsPreserved()
    {
        var reason = new string('x', 500);
        Assert.Equal(reason, _service.PlanEnabled(new("target", "version1", reason), false, Pending, Admin, At).History!.Reason);
        Assert.Null(_service.PlanEnabled(new("target", "version1", reason + "x"), false, Pending, Admin, At).History);
    }

    [Theory]
    [InlineData("old-version")]
    [InlineData("")]
    public void StaleOrMissingReviewStampProducesNoChangeOrEvent(string stamp)
    {
        var plan = _service.PlanApproval(new("target", stamp), Pending, Admin, At);
        Assert.Null(plan.History);
        Assert.Equal(Pending.Approval, plan.Approval);
        Assert.Contains(plan.Validation.Issues, x => x.Code == "stale");
        Assert.Null(_service.PlanEnabled(new("target", stamp, "Reason"), false, Pending, Admin, At).Moderation);
        Assert.Null(_service.PlanEnabled(new("target", stamp, "Reason"), false, Pending, Admin, At).History);
    }

    [Fact]
    public void WrongTargetOrUnknownStoredStateIsRejected()
    {
        Assert.Null(_service.PlanApproval(new("another", "version1"), Pending, Admin, At).History);
        Assert.Null(_service.PlanApproval(new("target", "version1"), Pending with { Role = (AccountRole)999 }, Admin, At).History);
        Assert.Null(_service.PlanEnabled(new("target", "version1", "Reason"), false, Pending with { Approval = (AccountApproval)999 }, Admin, At).History);
        Assert.Null(_service.PlanApproval(new("target", "version1"), Pending with { ConcurrencyStamp = null }, Admin, At).History);
    }

    [Fact]
    public void RepeatedTransitionsDoNotProduceAnotherEvent()
    {
        var approved = _service.PlanApproval(new("target", "version1"), Pending with { Approval = AccountApproval.Approved }, Admin, At);
        Assert.Null(approved.History);
        Assert.Contains(approved.Validation.Issues, x => x.Code == "already-approved");
        var enabled = _service.PlanEnabled(new("target", "version1", "Reason"), true, Pending, Admin, At);
        Assert.Null(enabled.History);
        Assert.Contains(enabled.Validation.Issues, x => x.Code == "already-in-state");
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void QueriesAreBoundedAndDoNotOverflow(int page, int pageSize)
    {
        Assert.False(_service.ValidateList(new(page, pageSize), Admin).IsValid);
        Assert.False(_service.ValidateHistory(new("target", page, pageSize), Admin).IsValid);
    }

    [Fact]
    public void QueryEnumsAndAccountIdsAreValidated()
    {
        Assert.True(_service.ValidateList(new(1, 100, AccountRole.Landlord, AccountApproval.PendingApproval, false), Admin).IsValid);
        Assert.False(_service.ValidateList(new(Role: (AccountRole)999), Admin).IsValid);
        Assert.False(_service.ValidateList(new(Approval: (AccountApproval)999), Admin).IsValid);
        Assert.False(_service.ValidateHistory(new(new string('x', 451)), Admin).IsValid);
    }

    [Fact]
    public void CommandsCannotSupplyRoleCredentialsOrApprovalOverride()
    {
        Assert.Equal(new[] { "AccountId", "ExpectedConcurrencyStamp" }, typeof(ApproveAccountRequest).GetProperties().Select(x => x.Name).Order());
        Assert.Equal(new[] { "AccountId", "ExpectedConcurrencyStamp", "Reason" }, typeof(AccountEnabledRequest).GetProperties().Select(x => x.Name).Order());
        Assert.DoesNotContain(typeof(AccountSummary).GetProperties(), x => x.Name is "PasswordHash" or "SecurityStamp" or "AccessFailedCount");
    }
}
