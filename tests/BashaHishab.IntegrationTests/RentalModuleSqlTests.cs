using System.Net;
using System.Text.RegularExpressions;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Application.Advances;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Common;
using BashaHishab.Application.Inquiries;
using BashaHishab.Application.Maintenance;
using BashaHishab.Application.Payments;
using BashaHishab.Application.Reports;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Inquiries;
using BashaHishab.Domain.Maintenance;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

// Real SQL, real Identity and the actual production services. Every fixture is explicitly scoped and cleaned up.
public sealed class RentalModuleSqlTests
{
    [SqlServerFact]
    public async Task HomepageUsesRealPublicEligibilityWithoutExposingAccountOrHiddenListingData()
    {
        await using var fixture = await Fixture.CreateAsync();
        using var client = await fixture.ClientAsync(fixture.OtherTenantId);
        var link = $"href=\"/listings/{fixture.ListingId}\"";
        var html = await client.GetStringAsync("/");
        Assert.Contains(link, html);
        Assert.DoesNotContain("Fixture address", html);
        await fixture.Database(async db =>
        {
            var listing = await db.Set<RentalListing>().SingleAsync(l => l.Id == fixture.ListingId);
            listing.AvailableFrom = fixture.Today.AddDays(1);
            await db.SaveChangesAsync();
        });
        Assert.DoesNotContain(link, await client.GetStringAsync("/"));
        await fixture.Database(async db =>
        {
            var listing = await db.Set<RentalListing>().SingleAsync(l => l.Id == fixture.ListingId);
            listing.AvailableFrom = fixture.Today;
            listing.Status = "Hidden";
            await db.SaveChangesAsync();
        });
        Assert.DoesNotContain(link, await client.GetStringAsync("/"));
    }

    [SqlServerFact]
    public async Task TenantOnboardingKeepsInvitationPendingAndMasksLookupWithoutProvider()
    {
        await using var fixture = await Fixture.CreateAsync();
        var phone = "+" + Random.Shared.NextInt64(100000000000, 999999999999);
        var created = await fixture.Run<ITenantOnboardingService, ModuleResult<TenantCreated>>(fixture.OwnerId,
            s => s.CreateAsync(new("Invitation fixture " + fixture.OwnerId, phone, null)));
        Assert.True(created.Succeeded);
        fixture.AdditionalAccountIds.Add(created.Data!.Id);
        var invitation = await fixture.Run<ITenantOnboardingService, ModuleResult<string>>(fixture.OwnerId, s => s.SendInvitationAsync(created.Data.Id));
        Assert.True(invitation.Succeeded);
        Assert.Contains("No setup token", invitation.Data);
        var search = await fixture.Run<ITenantOnboardingService, ModuleResult<ModulePage<TenantSearchItem>>>(fixture.OwnerId, s => s.SearchAsync(phone, 1));
        Assert.Single(search.Data!.Items);
        Assert.DoesNotContain(phone, System.Text.Json.JsonSerializer.Serialize(search.Data));
        await fixture.Database(async db =>
        {
            var account = await db.Users.SingleAsync(u => u.Id == created.Data.Id);
            Assert.Null(account.PasswordHash);
            Assert.Equal("PendingApproval", account.ApprovalStatus);
            Assert.True(account.IsEnabled);
            var tokens = await db.UserTokens.Where(t => t.UserId == account.Id).ToListAsync();
            Assert.Single(tokens);
            Assert.Equal("InvitationState", tokens[0].Name);
            Assert.Equal("Pending", tokens[0].Value);
        });
        // Exercise the actual framework setup token without pretending to deliver email.
        var token = await fixture.SetupTokenAsync(created.Data.Id);
        var setup = new TenantSetupRequest(created.Data.Id, token, "Fixture-only-Password9!");
        Assert.True((await fixture.Run<ITenantOnboardingService, AuthenticationResult>(fixture.OwnerId, s => s.CompleteSetupAsync(setup))).Succeeded);
        Assert.False((await fixture.Run<ITenantOnboardingService, AuthenticationResult>(fixture.OwnerId, s => s.CompleteSetupAsync(setup))).Succeeded);
        await fixture.Database(async db =>
        {
            var account = await db.Users.SingleAsync(u => u.Id == created.Data.Id);
            Assert.NotNull(account.PasswordHash);
            Assert.Equal("PendingApproval", account.ApprovalStatus);
        });
    }

    [SqlServerFact]
    public async Task PrepaidApplicationReportsAndDueDateAgreementUseAuthoritativeRecords()
    {
        await using var fixture = await Fixture.CreateAsync();
        var bill = await fixture.BillAsync();
        Assert.True((await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.PrepaidAsync(new(fixture.TenancyId, PrepaidEntryType.Received, 300, null, null, Guid.NewGuid())))).Succeeded);
        Assert.True((await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.PrepaidAsync(new(fixture.TenancyId, PrepaidEntryType.Applied, 200, bill, null, Guid.NewGuid())))).Succeeded);
        var ledger = await fixture.Run<ILedgerService, ModuleResult<LedgerView>>(fixture.TenantId, s => s.GetAsync(fixture.TenancyId, 1));
        Assert.Equal(100m, ledger.Data!.PrepaidBalance);
        Assert.Equal(0m, ledger.Data.DepositBalance);
        var month = new DateOnly(fixture.Today.Year, fixture.Today.Month, 1);
        var report = await fixture.Run<IReportService, ModuleResult<CollectionsReport>>(fixture.OwnerId, s => s.CollectionsAsync(month));
        Assert.Equal(300m, report.Data!.GrossRentalCollections);
        var overview = await fixture.Run<IReportService, ModuleResult<RentalOverview>>(fixture.OwnerId, s => s.OverviewAsync());
        Assert.Equal(300m, overview.Data!.OutstandingBills);
        var proposal = await fixture.Run<IAgreementService, ModuleResult<long>>(fixture.OwnerId, s => s.CreateAsync(new(bill, fixture.Today.AddDays(3), "Both parties agree to the proposed due date.")));
        Assert.True(proposal.Succeeded);
        var agreements = await fixture.Run<IAgreementService, ModuleResult<IReadOnlyList<AgreementView>>>(fixture.OwnerId, s => s.ListAsync(fixture.TenancyId));
        Assert.True((await fixture.Run<IAgreementService, ModuleResult<long>>(fixture.OwnerId, s => s.AcceptAsync(proposal.Data, agreements.Data![0].Version))).Succeeded);
        var before = await fixture.Run<IBillingService, ModuleResult<BillDetails>>(fixture.TenantId, s => s.GetAsync(bill));
        Assert.Equal(fixture.Today, before.Data!.Bill.DueDate);
        agreements = await fixture.Run<IAgreementService, ModuleResult<IReadOnlyList<AgreementView>>>(fixture.TenantId, s => s.ListAsync(fixture.TenancyId));
        Assert.True((await fixture.Run<IAgreementService, ModuleResult<long>>(fixture.TenantId, s => s.AcceptAsync(proposal.Data, agreements.Data![0].Version))).Succeeded);
        var after = await fixture.Run<IBillingService, ModuleResult<BillDetails>>(fixture.TenantId, s => s.GetAsync(bill));
        Assert.Equal(fixture.Today.AddDays(3), after.Data!.Bill.DueDate);
        Assert.Contains(after.Data.History, h => h.Event == "DueDateChanged");
    }

    [SqlServerFact]
    public async Task LandlordSubmissionRequiresAdminExceptionAndCannotBeSelfReviewed()
    {
        await using var fixture = await Fixture.CreateAsync();
        var bill = await fixture.BillAsync();
        var submission = await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId,
            s => s.SubmitAsync(new(fixture.TenancyId, bill, 100, fixture.Today, PaymentMethod.Bank, null)));
        Assert.True(submission.Succeeded);
        var page = await fixture.Run<IPaymentService, ModuleResult<ModulePage<PaymentView>>>(fixture.OwnerId, s => s.ListAsync(1));
        var row = page.Data!.Items.Single(p => p.Id == submission.Data);
        Assert.False(row.CanReview);
        Assert.False((await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId,
            s => s.ReviewAsync(row.Id, true, "Confirmed", Guid.NewGuid(), row.Version))).Succeeded);
        Assert.False((await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.TenantId,
            s => s.ReviewAsync(row.Id, true, "Confirmed", Guid.NewGuid(), row.Version))).Succeeded);
        string admin = "";
        await fixture.Database(async db => admin = await db.Users.Where(u => u.PrimaryRole == "admin" && u.IsEnabled && u.ApprovalStatus == "Approved").Select(u => u.Id).FirstAsync());
        var confirmed = await fixture.Run<IPaymentService, ModuleResult<long>>(admin,
            s => s.ReviewAsync(row.Id, true, "Confirmed owner-recorded payment", Guid.NewGuid(), row.Version));
        Assert.True(confirmed.Succeeded);
        Assert.True((await fixture.Run<IPaymentService, ModuleResult<ReceiptView>>(admin, s => s.ReceiptAsync(row.Id))).Succeeded);
    }

    [SqlServerFact]
    public async Task PendingTenanciesDoNotOccupyUnitAndBlockNewTransactions()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId,
            s => s.CreateAsync(new(fixture.VacantUnitId, fixture.OtherTenantId, fixture.Today.AddDays(1), 500, 5)));
        var second = await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId,
            s => s.CreateAsync(new(fixture.VacantUnitId, fixture.TenantId, fixture.Today.AddDays(2), 500, 5)));
        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        var details = await fixture.Run<ITenancyService, ModuleResult<TenancyDetails>>(fixture.OwnerId, s => s.GetAsync(first.Data));
        Assert.Equal("Pending", details.Data!.Tenancy.Status);
        Assert.False((await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId,
            s => s.TransitionAsync(first.Data, new("activate", details.Data.Tenancy.Version, null)))).Succeeded);
        Assert.False((await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId,
            s => s.DepositAsync(new(first.Data, DepositEntryType.Received, 100, null, Guid.NewGuid())))).Succeeded);
        Assert.False((await fixture.Run<IMaintenanceService, ModuleResult<long>>(fixture.OtherTenantId,
            s => s.OpenAsync(new(first.Data, MaintenanceCategory.Plumbing, "Leak")))).Succeeded);
        Assert.True((await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId,
            s => s.TransitionAsync(first.Data, new("cancel", details.Data.Tenancy.Version, null)))).Succeeded);
    }

    [SqlServerFact]
    public async Task ReceiptFailureRollsBackAllocationConfirmationHistoryAndCommandIdentity()
    {
        await using var fixture = await Fixture.CreateAsync();
        var bill = await fixture.BillAsync();
        var payment = await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.TenantId, s => s.SubmitAsync(new(fixture.TenancyId, bill, 100, fixture.Today, PaymentMethod.Cash, null)));
        var page = await fixture.Run<IPaymentService, ModuleResult<ModulePage<PaymentView>>>(fixture.OwnerId, s => s.ListAsync(1));
        var row = page.Data!.Items.Single(p => p.Id == payment.Data);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.ReviewWithReceiptFailure(payment.Data, row.Version));
        await fixture.Database(async db =>
        {
            Assert.Equal("submitted", (await db.Set<PaymentSubmission>().SingleAsync(p => p.Id == payment.Data)).Status);
            Assert.False(await db.Set<PaymentAllocation>().AnyAsync(a => a.PaymentId == payment.Data));
            Assert.False(await db.Set<Receipt>().AnyAsync(r => r.PaymentId == payment.Data));
            Assert.False(await db.Set<FinancialCommandResult>().AnyAsync(c => c.ResultPaymentId == payment.Data));
            Assert.False(await db.Set<FinancialActivity>().AnyAsync(h => h.PaymentId == payment.Data && h.EventType == "SubmissionConfirmed"));
        });
    }

    [SqlServerFact]
    public async Task RealIdentityRoleChangeChecksBlockersAndRecordsApprovedTransition()
    {
        await using var fixture = await Fixture.CreateAsync();
        string adminId = "";
        string ownerStamp = "";
        string tenantStamp = "";
        await fixture.Database(async db =>
        {
            adminId = await db.Users.Where(u => u.PrimaryRole == "admin" && u.ApprovalStatus == "Approved" && u.IsEnabled).Select(u => u.Id).FirstAsync();
            ownerStamp = (await db.Users.SingleAsync(u => u.Id == fixture.OwnerId)).ConcurrencyStamp!;
            tenantStamp = (await db.Users.SingleAsync(u => u.Id == fixture.OtherTenantId)).ConcurrencyStamp!;
        });
        var blocked = await fixture.Run<IRoleChangeService, ModuleResult<string>>(adminId, s => s.ChangeAsync(new(fixture.OwnerId, AccountRole.Tenant, "Requested role change", ownerStamp)));
        Assert.Contains(blocked.Validation.Issues, i => i.Code == "blocked");
        var changed = await fixture.Run<IRoleChangeService, ModuleResult<string>>(adminId, s => s.ChangeAsync(new(fixture.OtherTenantId, AccountRole.Landlord, "Requested role change", tenantStamp)));
        Assert.True(changed.Succeeded);
        await fixture.Database(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.Id == fixture.OtherTenantId);
            Assert.Equal("landlord", user.PrimaryRole);
            Assert.Equal("Approved", user.ApprovalStatus);
            Assert.NotEqual(tenantStamp, user.ConcurrencyStamp);
            Assert.True(await db.Set<AccountLifecycleEvent>().AnyAsync(h => h.AccountUserId == user.Id && h.EventType == "RoleChanged" && h.ActorUserId == adminId));
        });
    }

    [SqlServerFact]
    public async Task AuthenticatedMvcScreensAndBillFormWorkAgainstRealSql()
    {
        await using var fixture = await Fixture.CreateAsync();
        using var owner = await fixture.ClientAsync(fixture.OwnerId);
        var form = await owner.GetAsync("/bills/create/" + fixture.TenancyId);
        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        var html = await form.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(token);
        using var posted = await owner.PostAsync("/bills/create/" + fixture.TenancyId, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token),
            ["BillingMonth"] = new DateOnly(fixture.Today.Year, fixture.Today.Month, 1).ToString("yyyy-MM-dd"),
            ["DueDate"] = fixture.Today.ToString("yyyy-MM-dd"),
            ["Lines[0].Type"] = "Rent",
            ["Lines[0].Description"] = "Rent",
            ["Lines[0].Amount"] = "500"
        }));
        Assert.Equal(HttpStatusCode.Redirect, posted.StatusCode);
        string[] paths = ["/dashboard", "/tenancies", "/tenancies/" + fixture.TenancyId, "/bills", posted.Headers.Location!.OriginalString,
            "/payments", "/ledgers/" + fixture.TenancyId, "/maintenance", "/inquiries", "/owner/tenants?query=Module", "/owner/collections", "/payout-warnings", "/agreements/tenancy/" + fixture.TenancyId];
        foreach (var path in paths)
        {
            using var response = await owner.GetAsync(path);
            Assert.True(response.StatusCode == HttpStatusCode.OK, path + " returned " + response.StatusCode);
        }
        using var tenant = await fixture.ClientAsync(fixture.TenantId);
        Assert.Equal(HttpStatusCode.OK, (await tenant.GetAsync("/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await tenant.GetAsync("/payout-warnings")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await tenant.GetAsync("/owner/collections")).StatusCode);
        using var other = await fixture.ClientAsync(fixture.OtherTenantId);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/tenancies/" + fixture.TenancyId)).StatusCode);
    }

    [SqlServerFact]
    public async Task ConfirmationIsAtomicIdempotentAndReceiptsPreserveLabels()
    {
        await using var fixture = await Fixture.CreateAsync();
        var bill = await fixture.BillAsync();
        var submission = await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.TenantId, s => s.SubmitAsync(new(fixture.TenancyId, bill, 300, fixture.Today, PaymentMethod.Cash, null)));
        Assert.True(submission.Succeeded);
        var page = await fixture.Run<IPaymentService, ModuleResult<ModulePage<PaymentView>>>(fixture.OwnerId, s => s.ListAsync(1));
        var version = page.Data!.Items.Single(p => p.Id == submission.Data).Version;
        var key = Guid.NewGuid();
        var confirmed = await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId, s => s.ReviewAsync(submission.Data, true, "Received", key, version));
        Assert.True(confirmed.Succeeded);
        Assert.True((await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId, s => s.ReviewAsync(submission.Data, true, "Received", key, version))).Succeeded);
        Assert.False((await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId, s => s.ReviewAsync(submission.Data, true, "Different payload", key, version))).Succeeded);
        var balance = await fixture.Run<IBillingService, ModuleResult<BillDetails>>(fixture.TenantId, s => s.GetAsync(bill));
        Assert.Equal(200m, balance.Data!.Bill.Outstanding);
        await fixture.Database(async db => { var p = await db.Set<Property>().SingleAsync(p => p.Id == fixture.PropertyId); p.Name = "New mutable name"; await db.SaveChangesAsync(); });
        var receipt = await fixture.Run<IPaymentService, ModuleResult<ReceiptView>>(fixture.TenantId, s => s.ReceiptAsync(submission.Data));
        Assert.Equal("Module verification property", receipt.Data!.Property);
        await fixture.Database(async db =>
        {
            Assert.Equal(1, await db.Set<Receipt>().CountAsync(r => r.PaymentId == submission.Data));
            Assert.Equal(1, await db.Set<PaymentAllocation>().CountAsync(a => a.PaymentId == submission.Data));
            Assert.Equal(1, await db.Set<FinancialCommandResult>().CountAsync(c => c.ResultPaymentId == submission.Data));
        });
        var stranger = await fixture.Run<IBillingService, ModuleResult<BillDetails>>(fixture.OtherTenantId, s => s.GetAsync(bill));
        Assert.True(stranger.NotFound);
    }

    [SqlServerFact]
    public async Task ConcurrentConfirmationCannotOverallocateAndRejectedCommandsLeaveNoEffects()
    {
        await using var fixture = await Fixture.CreateAsync();
        var bill = await fixture.BillAsync();
        var first = await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.TenantId, s => s.SubmitAsync(new(fixture.TenancyId, bill, 300, fixture.Today, PaymentMethod.Cash, null)));
        var second = await fixture.Run<IPaymentService, ModuleResult<long>>(fixture.TenantId, s => s.SubmitAsync(new(fixture.TenancyId, bill, 300, fixture.Today, PaymentMethod.Bank, null)));
        var page = await fixture.Run<IPaymentService, ModuleResult<ModulePage<PaymentView>>>(fixture.OwnerId, s => s.ListAsync(1));
        var p1 = page.Data!.Items.Single(p => p.Id == first.Data);
        var p2 = page.Data.Items.Single(p => p.Id == second.Data);
        var results = await Task.WhenAll(
            fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId, s => s.ReviewAsync(first.Data, true, "Received", Guid.NewGuid(), p1.Version)),
            fixture.Run<IPaymentService, ModuleResult<long>>(fixture.OwnerId, s => s.ReviewAsync(second.Data, true, "Received", Guid.NewGuid(), p2.Version)));
        Assert.Equal(1, results.Count(r => r.Succeeded));
        await fixture.Database(async db =>
        {
            Assert.Equal(300m, await db.Set<PaymentAllocation>().Where(a => a.BillId == bill).SumAsync(a => a.Amount));
            Assert.Equal(1, await db.Set<Receipt>().CountAsync(r => r.PaymentId == first.Data || r.PaymentId == second.Data));
            Assert.Equal(1, await db.Set<FinancialCommandResult>().CountAsync(c => c.TenancyId == fixture.TenancyId));
        });
    }

    [SqlServerFact]
    public async Task ClosedRefundExceptionClearsWarningOnlyAfterBothBalancesAreRefunded()
    {
        await using var fixture = await Fixture.CreateAsync();
        var prepaid = await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.PrepaidAsync(new(fixture.TenancyId, PrepaidEntryType.Received, 100, null, null, Guid.NewGuid())));
        var deposit = await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.DepositAsync(new(fixture.TenancyId, DepositEntryType.Received, 200, null, Guid.NewGuid())));
        Assert.True(prepaid.Succeeded && deposit.Succeeded);
        var tenancy = await fixture.Run<ITenancyService, ModuleResult<TenancyDetails>>(fixture.OwnerId, s => s.GetAsync(fixture.TenancyId));
        Assert.True((await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId, s => s.TransitionAsync(fixture.TenancyId, new("close", tenancy.Data!.Tenancy.Version, fixture.Today)))).Succeeded);
        var partial = await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.DepositAsync(new(fixture.TenancyId, DepositEntryType.Refunded, 50, "Partial refund", Guid.NewGuid())));
        Assert.True(partial.Succeeded);
        var warnings = await fixture.Run<IReportService, ModuleResult<ModulePage<PayoutWarning>>>(fixture.OwnerId, s => s.WarningsAsync(1));
        Assert.Equal(150m, warnings.Data!.Items.Single(w => w.TenancyId == fixture.TenancyId).DepositRemaining);
        Assert.False((await fixture.Run<IReportService, ModuleResult<ModulePage<PayoutWarning>>>(fixture.TenantId, s => s.WarningsAsync(1))).Succeeded);
        var excess = await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.PrepaidAsync(new(fixture.TenancyId, PrepaidEntryType.Refunded, 101, null, null, Guid.NewGuid())));
        Assert.False(excess.Succeeded);
        Assert.True((await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.PrepaidAsync(new(fixture.TenancyId, PrepaidEntryType.Refunded, 100, null, null, Guid.NewGuid())))).Succeeded);
        Assert.True((await fixture.Run<ILedgerService, ModuleResult<long>>(fixture.OwnerId, s => s.DepositAsync(new(fixture.TenancyId, DepositEntryType.Refunded, 150, null, Guid.NewGuid())))).Succeeded);
        warnings = await fixture.Run<IReportService, ModuleResult<ModulePage<PayoutWarning>>>(fixture.OwnerId, s => s.WarningsAsync(1));
        Assert.DoesNotContain(warnings.Data!.Items, w => w.TenancyId == fixture.TenancyId);
    }

    [SqlServerFact]
    public async Task InquirySurvivesOccupancyAndMaintenanceHistoryTracksAllTransitions()
    {
        await using var fixture = await Fixture.CreateAsync();
        var inquiry = await fixture.Run<IInquiryService, ModuleResult<long>>(fixture.OtherTenantId, s => s.CreateAsync(fixture.ListingId, "Is this suitable?"));
        Assert.True(inquiry.Succeeded);
        var created = await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId, s => s.CreateAsync(new(fixture.VacantUnitId, fixture.OtherTenantId, fixture.Today, 500, 5)));
        Assert.True(created.Succeeded);
        var detail = await fixture.Run<IInquiryService, ModuleResult<InquiryDetails>>(fixture.OwnerId, s => s.GetAsync(inquiry.Data, 1));
        Assert.StartsWith("Closed", detail.Data!.Inquiry.ListingStatus);
        Assert.True((await fixture.Run<IInquiryService, ModuleResult<long>>(fixture.OwnerId, s => s.PostAsync(inquiry.Data, "Let's discuss the tenancy.", detail.Data.Inquiry.Version))).Succeeded);
        Assert.False((await fixture.Run<IInquiryService, ModuleResult<long>>(fixture.TenantId, s => s.CreateAsync(fixture.ListingId, "New thread"))).Succeeded);
        var repair = await fixture.Run<IMaintenanceService, ModuleResult<long>>(fixture.TenantId, s => s.OpenAsync(new(fixture.TenancyId, MaintenanceCategory.Plumbing, "Leak")));
        Assert.True(repair.Succeeded);
        var request = await fixture.Run<IMaintenanceService, ModuleResult<MaintenanceDetails>>(fixture.OwnerId, s => s.GetAsync(repair.Data));
        Assert.True((await fixture.Run<IMaintenanceService, ModuleResult<long>>(fixture.OwnerId, s => s.TransitionAsync(new(repair.Data, MaintenanceStatus.InProgress, "Working on it"), request.Data!.Request.Version))).Succeeded);
        request = await fixture.Run<IMaintenanceService, ModuleResult<MaintenanceDetails>>(fixture.OwnerId, s => s.GetAsync(repair.Data));
        Assert.True((await fixture.Run<IMaintenanceService, ModuleResult<long>>(fixture.OwnerId, s => s.TransitionAsync(new(repair.Data, MaintenanceStatus.Resolved, "Fixed"), request.Data!.Request.Version))).Succeeded);
        request = await fixture.Run<IMaintenanceService, ModuleResult<MaintenanceDetails>>(fixture.TenantId, s => s.GetAsync(repair.Data));
        Assert.Equal(3, request.Data!.History.Count);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly WebApplicationFactory<Program> _factory;
        public string OwnerId { get; } = Guid.NewGuid().ToString("N");
        public string TenantId { get; } = Guid.NewGuid().ToString("N");
        public string OtherTenantId { get; } = Guid.NewGuid().ToString("N");
        public List<string> AdditionalAccountIds { get; } = [];
        public long PropertyId { get; private set; }
        public long UnitId { get; private set; }
        public long VacantUnitId { get; private set; }
        public long TenancyId { get; private set; }
        public long ListingId { get; private set; }
        public DateOnly Today { get; } = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka")));
        private Fixture(string connection) => _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        public static async Task<Fixture> CreateAsync()
        {
            var connection = Environment.GetEnvironmentVariable("BASHAHISHAB_SQL_VERIFICATION_CONNECTION")!;
            if (!new SqlConnectionStringBuilder(connection).InitialCatalog.EndsWith("_Development", StringComparison.Ordinal)) throw new InvalidOperationException("Module fixtures require an explicitly designated _Development database.");
            var fixture = new Fixture(connection);
            try
            {
                await fixture.Database(async db =>
                {
                    foreach (var (id, role) in new[] { (fixture.OwnerId, "landlord"), (fixture.TenantId, "tenant"), (fixture.OtherTenantId, "tenant") })
                        db.Add(new ApplicationUser
                        {
                            Id = id,
                            UserName = id,
                            NormalizedUserName = id.ToUpperInvariant(),
                            FullName = "Module fixture " + role,
                            PhoneNumber = "+" + Random.Shared.NextInt64(100000000000, 999999999999),
                            SecurityStamp = Guid.NewGuid().ToString(),
                            ConcurrencyStamp = Guid.NewGuid().ToString(),
                            PrimaryRole = role,
                            ApprovalStatus = "Approved",
                            IsEnabled = true,
                            CreatedAt = DateTime.UtcNow
                        });
                    var property = new Property { LandlordId = fixture.OwnerId, Name = "Module verification property", Address = "Fixture address", Area = "Fixture area", CityTown = "Dhaka", CreatedAt = DateTime.UtcNow };
                    db.Add(property);
                    await db.SaveChangesAsync();
                    fixture.PropertyId = property.Id;
                    var unit = new Unit { PropertyId = property.Id, UnitLabel = "Fixture A", DefaultRent = 500, Bedrooms = 1, Bathrooms = 1, CreatedAt = DateTime.UtcNow };
                    var vacant = new Unit { PropertyId = property.Id, UnitLabel = "Fixture B", DefaultRent = 500, Bedrooms = 1, Bathrooms = 1, CreatedAt = DateTime.UtcNow };
                    db.AddRange(unit, vacant);
                    await db.SaveChangesAsync();
                    fixture.UnitId = unit.Id;
                    fixture.VacantUnitId = vacant.Id;
                    var listing = new RentalListing { UnitId = vacant.Id, Title = "Fixture listing", Description = "Real SQL verification", AdvertisedRent = 500, Status = "Published", AvailabilityStatus = "Available", AvailableFrom = fixture.Today, CreatedAt = DateTime.UtcNow, PublishedAt = DateTime.UtcNow };
                    db.Add(listing);
                    await db.SaveChangesAsync();
                    fixture.ListingId = listing.Id;
                    db.Add(new ListingAudience { ListingId = listing.Id, Audience = "Small Family" });
                    await db.SaveChangesAsync();
                });
                var tenancy = await fixture.Run<ITenancyService, ModuleResult<long>>(fixture.OwnerId, s => s.CreateAsync(new(fixture.UnitId, fixture.TenantId, fixture.Today, 500, 5)));
                Assert.True(tenancy.Succeeded);
                fixture.TenancyId = tenancy.Data;
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async Task<long> BillAsync()
        {
            var result = await Run<IBillingService, ModuleResult<long>>(OwnerId, s => s.CreateAsync(new(TenancyId, new(Today.Year, Today.Month, 1), Today, [new(ChargeType.Rent, "Rent", 500)])));
            Assert.True(result.Succeeded);
            return result.Data;
        }
        public async Task<T> Run<TService, T>(string userId, Func<TService, Task<T>> action) where TService : notnull
            => await RunOn(_factory, userId, action);
        private static async Task<T> RunOn<TService, T>(WebApplicationFactory<Program> factory, string userId, Func<TService, Task<T>> action) where TService : notnull
        {
            using var scope = factory.Services.CreateScope();
            var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(userId) ?? throw new InvalidOperationException("Fixture identity missing.");
            var principal = await scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>().CreateAsync(user);
            accessor.HttpContext = new DefaultHttpContext { User = principal, RequestServices = scope.ServiceProvider };
            try { return await action(scope.ServiceProvider.GetRequiredService<TService>()); }
            finally { accessor.HttpContext = null; }
        }
        public async Task<ModuleResult<long>> ReviewWithReceiptFailure(long id, string version)
        {
            await using var host = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.ConfigureDbContext<BashaHishabDbContext>(options => options.AddInterceptors(new ReceiptFailureInterceptor()))));
            return await RunOn<IPaymentService, ModuleResult<long>>(host, OwnerId, s => s.ReviewAsync(id, true, "Received", Guid.NewGuid(), version));
        }
        public async Task<HttpClient> ClientAsync(string userId)
        {
            using var scope = _factory.Services.CreateScope();
            var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("localhost");
            accessor.HttpContext = context;
            try
            {
                var user = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(userId);
                await scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>().SignInAsync(user!, false);
                var cookies = new CookieContainer();
                foreach (var value in context.Response.Headers.SetCookie) cookies.SetCookies(new Uri("https://localhost"), value!);
                // Real protected Identity cookie, not a replacement authentication handler.
                return _factory.CreateDefaultClient(new Uri("https://localhost"), new CookieContainerHandler(cookies));
            }
            finally { accessor.HttpContext = null; }
        }
        public async Task<string> SetupTokenAsync(string userId)
        {
            using var scope = _factory.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByIdAsync(userId);
            return Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user!)));
        }
        public async Task Database(Func<BashaHishabDbContext, Task> action)
        {
            using var scope = _factory.Services.CreateScope();
            await action(scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>());
        }
        public async ValueTask DisposeAsync()
        {
            try
            {
                await Database(async db =>
                {
                    // Explicit fixture PKs only. Never delete records belonging to an existing development user.
                    await using var cleanup = await db.Database.BeginTransactionAsync();
                    foreach (var id in AdditionalAccountIds)
                    {
                        await db.Set<AccountLifecycleEvent>().Where(e => e.AccountUserId == id).ExecuteDeleteAsync();
                        await db.UserTokens.Where(e => e.UserId == id).ExecuteDeleteAsync();
                        await db.Users.Where(u => u.Id == id).ExecuteDeleteAsync();
                    }
                    var tenancies = db.Set<Tenancy>().Where(t => t.UnitId == UnitId || t.UnitId == VacantUnitId).Select(t => t.Id);
                    var bills = db.Set<Bill>().Where(b => tenancies.Contains(b.TenancyId)).Select(b => b.Id);
                    var payments = db.Set<PaymentSubmission>().Where(p => tenancies.Contains(p.TenancyId)).Select(p => p.Id);
                    var inquiries = db.Set<ListingInquiry>().Where(i => i.ListingId == ListingId).Select(i => i.Id);
                    var repairs = db.Set<MaintenanceRequest>().Where(r => tenancies.Contains(r.TenancyId)).Select(r => r.Id);
                    await db.Set<FinancialCommandResult>().Where(c => tenancies.Contains(c.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<FinancialActivity>().Where(h => h.ActorUserId == OwnerId || h.ActorUserId == TenantId || h.ActorUserId == OtherTenantId
                        || (h.PaymentId != null && payments.Contains(h.PaymentId.Value))
                        || (h.AllocationId != null && db.Set<PaymentAllocation>().Any(a => a.Id == h.AllocationId && payments.Contains(a.PaymentId)))).ExecuteDeleteAsync();
                    await db.Set<BillActivity>().Where(h => bills.Contains(h.BillId)).ExecuteDeleteAsync();
                    await db.Set<Receipt>().Where(r => payments.Contains(r.PaymentId)).ExecuteDeleteAsync();
                    await db.Set<PaymentAllocation>().Where(a => payments.Contains(a.PaymentId)).ExecuteDeleteAsync();
                    await db.Set<PaymentSubmission>().Where(p => tenancies.Contains(p.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<AgreementAcceptance>().Where(a => db.Set<TenancyAgreement>().Any(g => g.Id == a.AgreementId && tenancies.Contains(g.TenancyId))).ExecuteDeleteAsync();
                    await db.Set<TenancyAgreement>().Where(a => tenancies.Contains(a.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<PrepaidLedgerEntry>().Where(e => tenancies.Contains(e.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<DepositLedgerEntry>().Where(e => tenancies.Contains(e.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<BillItem>().Where(i => bills.Contains(i.BillId)).ExecuteDeleteAsync();
                    await db.Set<Bill>().Where(b => tenancies.Contains(b.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<MaintenanceUpdate>().Where(u => repairs.Contains(u.RequestId)).ExecuteDeleteAsync();
                    await db.Set<MaintenanceRequest>().Where(r => tenancies.Contains(r.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<InquiryMessage>().Where(m => inquiries.Contains(m.InquiryId)).ExecuteDeleteAsync();
                    await db.Set<InquiryActivity>().Where(h => inquiries.Contains(h.InquiryId)).ExecuteDeleteAsync();
                    await db.Set<ListingInquiry>().Where(i => i.ListingId == ListingId).ExecuteDeleteAsync();
                    await db.Set<ListingActivity>().Where(h => h.ListingId == ListingId).ExecuteDeleteAsync();
                    await db.Set<ListingAudience>().Where(a => a.ListingId == ListingId).ExecuteDeleteAsync();
                    await db.Set<RentalListing>().Where(l => l.Id == ListingId).ExecuteDeleteAsync();
                    await db.Set<TenancyActivity>().Where(h => tenancies.Contains(h.TenancyId)).ExecuteDeleteAsync();
                    await db.Set<Tenancy>().Where(t => t.UnitId == UnitId || t.UnitId == VacantUnitId).ExecuteDeleteAsync();
                    await db.Set<Unit>().Where(u => u.PropertyId == PropertyId).ExecuteDeleteAsync();
                    await db.Set<Property>().Where(p => p.Id == PropertyId).ExecuteDeleteAsync();
                    await db.Set<AccountLifecycleEvent>().Where(h => h.AccountUserId == OwnerId || h.AccountUserId == TenantId || h.AccountUserId == OtherTenantId).ExecuteDeleteAsync();
                    await db.Users.Where(u => u.Id == OwnerId || u.Id == TenantId || u.Id == OtherTenantId).ExecuteDeleteAsync();
                    await cleanup.CommitAsync();
                });
            }
            finally { await _factory.DisposeAsync(); }
        }
    }
    private sealed class ReceiptFailureInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Receipt>().Any(e => e.State == EntityState.Added)) throw new InvalidOperationException("Injected receipt failure for rollback verification.");
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}

