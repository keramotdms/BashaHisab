using BashaHishab.Application.Accounts;

namespace BashaHishab.UnitTests;

public sealed class AdminBootstrapRulesTests
{
    private static AdminBootstrapRequest Valid => new("Initial administrator", "+880 1700-000001", null, "Operator reference");

    [Fact]
    public void FirstRunIsAllowedAndProducesApprovedEnabledAdminHistory()
    {
        Assert.True(AdminBootstrapRules.CheckInitialAdmin(false).Succeeded);
        Assert.Empty(AdminBootstrapRules.Validate(Valid, "not-logged"));
        var instant = new DateTime(2026, 10, 5, 0, 0, 0, DateTimeKind.Utc);
        var history = AdminBootstrapRules.CreateHistory("identity-id", Valid.OperatorIdentifier, instant);
        Assert.Equal(new[] { "BootstrapCreated", "BootstrapApproved" }, history.Select(x => x.EventType));
        Assert.All(history, item =>
        {
            Assert.Equal("identity-id", item.AccountUserId);
            Assert.Null(item.ActorUserId);
            Assert.Equal("Operator reference", item.OperatorIdentifier);
            Assert.Equal("OperatorBootstrap", item.Source);
            Assert.Equal(instant, item.OccurredAt);
            Assert.Equal("admin", item.NewRole);
            Assert.Equal("Approved", item.NewApproval);
            Assert.True(item.NewEnabled);
        });
    }

    [Fact]
    public void AnyExistingAdminBlocksBootstrap()
    {
        var result = AdminBootstrapRules.CheckInitialAdmin(true);
        Assert.False(result.Succeeded);
        Assert.Contains("regardless of approval or enabled status", Assert.Single(result.Errors));
    }

    [Theory]
    [InlineData("", "+8801700000001", null, "operator", "secret")]
    [InlineData("Name", "01700000001", null, "operator", "secret")]
    [InlineData("Name", "+8801700000001", "invalid", "operator", "secret")]
    [InlineData("Name", "+8801700000001", null, " ", "secret")]
    [InlineData("Name", "+8801700000001", null, "operator", "")]
    public void InvalidInputsAreRejectedWithoutReturningPassword(string name, string phone, string? email, string actor, string password)
    {
        var errors = AdminBootstrapRules.Validate(new(name, phone, email, actor), password);
        Assert.NotEmpty(errors);
        Assert.DoesNotContain(errors, error => error.Contains("secret", StringComparison.Ordinal));
    }

    [Fact]
    public void SchemaLengthsAreEnforced()
    {
        Assert.Empty(AdminBootstrapRules.Validate(Valid with { FullName = new('a', 120), OperatorIdentifier = new('b', 200) }, "secret"));
        Assert.Equal(2, AdminBootstrapRules.Validate(Valid with { FullName = new('a', 121), OperatorIdentifier = new('b', 201) }, "secret").Count);
    }
}
