using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.UnitTests;

public sealed class DemoFixtureRulesTests
{
    private static DemoAccountInput[] Accounts() => Enumerable.Range(0, 7).Select(i => new DemoAccountInput("Acceptance account " + i,
        "+880170000000" + i, null, i < 5 ? AccountRole.Tenant : AccountRole.Landlord, "Test-only-A1!")).ToArray();
    [Fact] public void MinimumAcceptancePopulationWithConfiguredPhonesIsValid() => Assert.Empty(DemoFixtureRules.Validate(Accounts()));
    [Fact] public void InsufficientPopulationIsRejected() => Assert.NotEmpty(DemoFixtureRules.Validate(Accounts().Take(5).ToArray()));
    [Fact]
    public void AdminFixturesAndDuplicateIdentifiersAreRejected()
    {
        var accounts = Accounts();
        accounts[0] = accounts[0] with { Role = AccountRole.Admin, PhoneNumber = accounts[1].PhoneNumber };
        Assert.Contains(DemoFixtureRules.Validate(accounts), e => e.Contains("self-registration"));
        Assert.Contains(DemoFixtureRules.Validate(accounts), e => e.Contains("unique"));
    }
}
