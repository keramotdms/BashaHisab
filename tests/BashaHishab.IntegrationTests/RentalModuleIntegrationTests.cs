using System.Net;
using BashaHishab.Application.Accounts;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BashaHishab.IntegrationTests;

public sealed class RentalModuleIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public RentalModuleIntegrationTests(WebApplicationFactory<Program> factory) => _factory = factory;
    [Theory]
    [InlineData("/tenancies")]
    [InlineData("/bills")]
    [InlineData("/payments")]
    [InlineData("/ledgers/1")]
    [InlineData("/maintenance")]
    [InlineData("/inquiries")]
    [InlineData("/owner/tenants")]
    [InlineData("/owner/collections")]
    [InlineData("/payout-warnings")]
    [InlineData("/agreements/tenancy/1")]
    public async Task AnonymousRequestsCannotReadPrivateModules(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.OriginalString);
    }
    [Theory]
    [InlineData("/payments/1/review")]
    [InlineData("/tenancies/1/transition")]
    [InlineData("/ledgers/1/prepaid")]
    [InlineData("/admin/accounts/account/role-change")]
    public async Task MutationRoutesDoNotAcceptGet(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }
    [Fact]
    public async Task SetupPostRequiresAntiforgeryBeforeAnyIdentityWrite()
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.PostAsync("/account/tenant-setup", new FormUrlEncodedContent(new Dictionary<string, string> { ["AccountId"] = "invalid", ["Token"] = "invalid", ["Password"] = "not-a-real-credential" }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    [Fact]
    public void UnconfiguredEmailAdapterCannotSimulateDelivery() => Assert.False(new PendingTenantInvitationDelivery().IsConfigured);
    [Fact]
    public void IdempotencyFingerprintRejectsChangedSemanticInput()
    {
        var one = FinancialCommands.Fingerprint(new { Bill = 1, Amount = 10m });
        var same = FinancialCommands.Fingerprint(new { Bill = 1, Amount = 10m });
        var changed = FinancialCommands.Fingerprint(new { Bill = 2, Amount = 10m });
        Assert.Equal(one, same);
        Assert.Equal(one, FinancialCommands.Fingerprint(new { Amount = 10.00m, Bill = 1 }));
        Assert.False(FinancialCommands.Match(new() { RequestFingerprint = one }, changed).IsValid);
    }
}
