using BashaHishab.Application.Advances;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Common;
using BashaHishab.Application.Maintenance;
using BashaHishab.Application.Marketplace;
using BashaHishab.Application.Payments;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Maintenance;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.Tenancies;

namespace BashaHishab.UnitTests;

public sealed class ApplicationValidationTests
{
    private static readonly DateOnly Today = new(2026, 10, 5);
    private static readonly BusinessActor Owner = new("owner", AccountRole.Landlord, AccountApproval.Approved, true);
    private static readonly BusinessActor Tenant = new("tenant", AccountRole.Tenant, AccountApproval.Approved, true);
    private static readonly BusinessActor Admin = new("admin", AccountRole.Admin, AccountApproval.Approved, true);
    private static readonly TenancyContext Tenancy = new(1, 2, Tenant.UserId, Owner.UserId, TenancyStatus.Active);
    private static readonly ListingRequest Listing = new(2, "Flat", "Public description", 500,
        ListingAvailability.Available, Today, [ListingAudienceType.SmallFamily]);
    private static readonly ListingContext ListingState = new(2, Owner.UserId, ListingStatus.Draft, false, false);
    private static readonly PaymentRequest Claim = new(1, 3, 200, Today, PaymentMethod.Cash, null);
    private static readonly BillTargetContext Bill = new(3, 1, 300);
    private static readonly PaymentReviewContext Review = new(4, Tenancy, 3, Tenant.UserId, 200,
        PaymentReviewStatus.Submitted, Bill, false, false);

    [Theory]
    [InlineData(AccountApproval.PendingApproval, true)]
    [InlineData(AccountApproval.Approved, false)]
    public void ProtectedValidationRequiresApprovalAndEnabledStatus(AccountApproval approval, bool enabled)
    {
        var result = new PropertyUnitValidationService().ValidateProperty(new("House", "Address", "Area", "City"),
            Owner with { Approval = approval, IsEnabled = enabled });
        Assert.Contains(result.Issues, x => x.Kind == ValidationIssueKind.Forbidden);
    }

    [Fact]
    public void PropertyAndUnitOwnershipDoesNotUseAnAdminBypass()
    {
        var service = new PropertyUnitValidationService();
        var request = new UnitRequest(5, "A", 0, "  ", 1, 1, null);
        var context = new PropertyContext(5, Owner.UserId, false);
        Assert.True(service.ValidateUnit(request, context, Owner).IsValid);
        Assert.False(service.ValidateUnit(request, context, Admin).IsValid);
        Assert.False(service.ValidateUnit(request, context with { LandlordId = "other" }, Owner).IsValid);
        Assert.False(service.ValidateUnit(request, context with { UnitLabelAlreadyExists = true }, Owner).IsValid);
        Assert.Equal("  ", request.PropertyType); // approved blank input is not normalized away
    }

    [Theory]
    [InlineData(null, 1, true)]
    [InlineData(1, 1, true)]
    [InlineData(0, 1, false)]
    [InlineData(-1, 1, false)]
    [InlineData(2147483647, 2147483647, true)]
    [InlineData(1, 0, false)]
    public void UnitWholeNumberConstraintsHaveNoInventedBusinessMaximum(int? size, int bedrooms, bool valid)
    {
        var result = new PropertyUnitValidationService().ValidateUnit(new(5, "A", 0, null, bedrooms, 1, size),
            new(5, Owner.UserId, false), Owner);
        Assert.Equal(valid, result.IsValid);
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("0.01", true)]
    [InlineData("0.001", false)]
    [InlineData("9999999999.99", true)]
    [InlineData("10000000000", false)]
    public void MoneyIsValidatedWithoutRoundingOrInventingFinancialEffects(string amount, bool valid)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
        var result = new ListingValidationService().ValidateDetails(Listing with { AdvertisedRent = value }, ListingState, Owner);
        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void ListingsRequireKnownDistinctAudiencesAndConditionalAvailableDate()
    {
        var service = new ListingValidationService();
        Assert.False(service.ValidateDetails(Listing with { Audiences = [] }, ListingState, Owner).IsValid);
        Assert.False(service.ValidateDetails(Listing with { Audiences = [ListingAudienceType.Bachelor, ListingAudienceType.Bachelor] }, ListingState, Owner).IsValid);
        Assert.False(service.ValidateDetails(Listing with { Audiences = [(ListingAudienceType)99] }, ListingState, Owner).IsValid);
        Assert.False(service.ValidateDetails(Listing with { AvailableFrom = null }, ListingState, Owner).IsValid);
        Assert.True(service.ValidateDetails(Listing with { Availability = ListingAvailability.NotAvailable, AvailableFrom = null }, ListingState, Owner).IsValid);
    }

    [Theory]
    [InlineData(ListingStatus.Published, ListingAvailability.Available, 0, false, true)]
    [InlineData(ListingStatus.Published, ListingAvailability.Available, 1, false, false)]
    [InlineData(ListingStatus.Published, ListingAvailability.Available, -1, true, false)]
    [InlineData(ListingStatus.Hidden, ListingAvailability.Available, 0, false, false)]
    [InlineData(ListingStatus.Paused, ListingAvailability.Available, 0, false, false)]
    [InlineData(ListingStatus.Draft, ListingAvailability.Available, 0, false, false)]
    [InlineData(ListingStatus.Published, ListingAvailability.NotAvailable, -1, false, false)]
    public void PublicVisibilityHonorsBusinessDateAndExplicitAvailability(ListingStatus status,
        ListingAvailability availability, int offset, bool occupied, bool visible)
    {
        var response = new ListingValidationService().GetPublicVisibility(new(status, availability, Today.AddDays(offset), occupied), Today);
        Assert.Equal(visible, response.IsVisible);
    }

    [Fact]
    public void PublicationRejectsOccupiedDuplicateHiddenAndUnownedUnits()
    {
        var service = new ListingValidationService();
        Assert.True(service.ValidatePublish(Listing, ListingState, Owner).IsValid);
        Assert.False(service.ValidatePublish(Listing, ListingState with { HasActiveTenancy = true }, Owner).IsValid);
        Assert.False(service.ValidatePublish(Listing, ListingState with { HasOtherPublishedListing = true }, Owner).IsValid);
        Assert.False(service.ValidatePublish(Listing, ListingState with { Status = ListingStatus.Hidden }, Owner).IsValid);
        Assert.False(service.ValidatePublish(Listing, ListingState with { LandlordId = "other" }, Owner).IsValid);
    }

    [Theory]
    [InlineData(0L, false)]
    [InlineData(1L, true)]
    [InlineData(4194304L, true)]
    [InlineData(4194305L, false)]
    public void ImageByteLimitIsExact(long bytes, bool valid)
    {
        var result = new ImageValidationService().ValidateMetadata(new(5, null, bytes), new(5, Owner.UserId, 0, ImageFormat.Png, false), Owner);
        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void ImagesRequireVerifiedFormatCountAndAnExactOrderPermutation()
    {
        var service = new ImageValidationService();
        var input = new ImageMetadataRequest(5, " ", 1);
        Assert.False(service.ValidateMetadata(input, new(5, Owner.UserId, 4, ImageFormat.Jpeg, false), Owner).IsValid);
        Assert.True(service.ValidateMetadata(input, new(5, Owner.UserId, 4, ImageFormat.Jpeg, true), Owner).IsValid);
        Assert.False(service.ValidateMetadata(input, new(5, Owner.UserId, 0, null, false), Owner).IsValid);
        Assert.False(service.ValidateMetadata(input, new(5, Owner.UserId, 0, (ImageFormat)99, false), Owner).IsValid);
        Assert.Null(service.NormalizeCaption(" \t "));
        Assert.Equal(" Caption ", service.NormalizeCaption(" Caption "));
        var context = new ImageOrderContext(5, Owner.UserId, [10, 20]);
        Assert.True(service.ValidateOrder(new(5, [20, 10]), context, Owner).IsValid);
        Assert.False(service.ValidateOrder(new(5, [10, 10]), context, Owner).IsValid);
        Assert.False(service.ValidateOrder(new(5, [10, 30]), context, Owner).IsValid);
    }

    [Fact]
    public void BillingRequiresRentLinesValidMonthAndAuthoritativeUniqueness()
    {
        var service = new BillingValidationService();
        var request = new BillRequest(1, new(2026, 10, 1), Today, [new(ChargeType.Rent, "Rent", 500)]);
        Assert.True(service.ValidateBill(request, new(Tenancy, false), Owner).IsValid);
        Assert.False(service.ValidateBill(request, new(Tenancy, true), Owner).IsValid);
        Assert.False(service.ValidateBill(request with { BillingMonth = Today }, new(Tenancy, false), Owner).IsValid);
        Assert.False(service.ValidateBill(request with { Lines = [null] }, new(Tenancy, false), Owner).IsValid);
        Assert.False(service.ValidateBill(request with { Lines = [new(ChargeType.Water, "Water", 0)] }, new(Tenancy, false), Owner).IsValid);
    }

    [Theory]
    [InlineData(0, -1, BillPaymentState.Unpaid, BillDueState.Overdue)]
    [InlineData(200, -1, BillPaymentState.PartiallyPaid, BillDueState.Overdue)]
    [InlineData(200, 0, BillPaymentState.PartiallyPaid, BillDueState.NotOverdue)]
    [InlineData(500, -1, BillPaymentState.Paid, BillDueState.NotOverdue)]
    public void PaymentAndDueStatesAreIndependent(int applied, int dueOffset, BillPaymentState payment, BillDueState due)
    {
        var response = new BillingValidationService().CalculateBalance(new(500, applied, Today.AddDays(dueOffset), Today));
        Assert.True(response.Validation.IsValid);
        Assert.Equal(500m - applied, response.Outstanding);
        Assert.Equal(payment, response.PaymentState);
        Assert.Equal(due, response.DueState);
    }

    [Fact]
    public void OverallocatedBalanceDoesNotProduceAFakeOrNegativeResult()
    {
        var response = new BillingValidationService().CalculateBalance(new(500, 501, Today, Today));
        Assert.False(response.Validation.IsValid);
        Assert.Null(response.Outstanding);
        Assert.Null(response.PaymentState);
    }

    [Theory]
    [InlineData(PaymentMethod.Cash)]
    [InlineData(PaymentMethod.Bank)]
    [InlineData(PaymentMethod.Bkash)]
    [InlineData(PaymentMethod.Nagad)]
    [InlineData(PaymentMethod.Other)]
    public void EveryMethodRequiresItsSelectedSameTenancyBill(PaymentMethod method)
    {
        var service = new PaymentValidationService();
        var context = new PaymentSubmissionContext(Tenancy, Bill);
        Assert.True(service.ValidateSubmission(Claim with { Method = method }, context, Tenant).IsValid);
        Assert.True(service.ValidateSubmission(Claim with { Method = method }, context, Owner).IsValid);
        Assert.False(service.ValidateSubmission(Claim with { TargetBillId = 0, Method = method }, context, Tenant).IsValid);
        Assert.False(service.ValidateSubmission(Claim, context with { Bill = Bill with { TenancyId = 999 } }, Tenant).IsValid);
        Assert.False(service.ValidateSubmission(Claim, context, Admin).IsValid);
    }

    [Fact]
    public void ConfirmationUsesCurrentBalanceAndDoesNotSilentlyAdjustSubmission()
    {
        var service = new PaymentValidationService();
        var request = new ConfirmPaymentRequest(4, "Verified", Guid.NewGuid());
        Assert.True(service.ValidateConfirmation(request, Review, Owner).IsValid);
        Assert.False(service.ValidateConfirmation(request, Review with { Bill = Bill with { Outstanding = 199 } }, Owner).IsValid);
        Assert.False(service.ValidateConfirmation(request with { ConfirmationNote = " " }, Review, Owner).IsValid);
        Assert.False(service.ValidateConfirmation(request with { IdempotencyKey = Guid.Empty }, Review, Owner).IsValid);
        Assert.False(service.ValidateConfirmation(request, Review with { Status = PaymentReviewStatus.Confirmed }, Owner).IsValid);
        Assert.False(service.ValidateConfirmation(request, Review with { HasReceipt = true }, Owner).IsValid);
        Assert.False(service.ValidateConfirmation(request, Review with { Bill = Bill with { BillId = 99 } }, Owner).IsValid);
        // Excess at submission is not an invented confirmation or auto-rejection rule.
        Assert.True(service.ValidateSubmission(Claim with { Amount = 400 }, new(Tenancy, Bill), Tenant).IsValid);
        Assert.Equal(200, Review.Amount);
        Assert.Equal(3, Review.TargetBillId);
    }

    [Fact]
    public void ReviewPermissionsEnforceTheExactAdminExceptionAndSelfReviewBan()
    {
        var service = new PaymentValidationService();
        var request = new ConfirmPaymentRequest(4, "Verified", Guid.NewGuid());
        Assert.False(service.ValidateConfirmation(request, Review, Admin).IsValid);
        Assert.False(service.ValidateConfirmation(request, Review, Owner with { UserId = "other" }).IsValid);
        var landlordSubmission = Review with { SubmittedByUserId = Owner.UserId };
        Assert.False(service.ValidateConfirmation(request, landlordSubmission, Owner).IsValid);
        Assert.True(service.ValidateConfirmation(request, landlordSubmission, Admin).IsValid);
        Assert.False(service.ValidateRejection(new(4, " ", Guid.NewGuid()), landlordSubmission, Admin).IsValid);
        Assert.True(service.ValidateRejection(new(4, "Not received", Guid.NewGuid()), landlordSubmission, Admin).IsValid);
    }

    [Theory]
    [InlineData(TenancyStatus.Pending)]
    [InlineData(TenancyStatus.Closed)]
    public void PendingAndClosedWritesAreRejectedAcrossModules(TenancyStatus status)
    {
        var tenancy = Tenancy with { Status = status };
        ValidationResult[] results =
        [
            new BillingValidationService().ValidateBill(new(1, new(2026, 10, 1), Today, [new(ChargeType.Rent, "Rent", 500)]), new(tenancy, false), Owner),
            new PaymentValidationService().ValidateSubmission(Claim, new(tenancy, Bill), Tenant),
            new PaymentValidationService().ValidateConfirmation(new(4, "Verified", Guid.NewGuid()), Review with { Tenancy = tenancy }, Owner),
            new LedgerValidationService().ValidateDeposit(new(1, DepositEntryType.Received, 1, null, Guid.NewGuid()), new(tenancy, 0, 0, null), Owner),
            new MaintenanceValidationService().ValidateOpening(new(1, MaintenanceCategory.Plumbing, "Leak"), tenancy, Tenant)
        ];
        Assert.All(results, result =>
        {
            Assert.False(result.IsValid);
            Assert.False(result.RequiresDecision);
            Assert.Contains(result.Issues, x => x.Code == "readOnly");
        });
    }

    [Fact]
    public void PrepaidApplicationAndRefundRespectSeparateNonnegativeBalances()
    {
        var service = new LedgerValidationService();
        var context = new LedgerContext(Tenancy, 100, 500, Bill);
        var request = new PrepaidRequest(1, PrepaidEntryType.Applied, 100, 3, null, Guid.NewGuid());
        Assert.True(service.ValidatePrepaid(request, context, Owner).IsValid);
        Assert.False(service.ValidatePrepaid(request with { Amount = 101 }, context, Owner).IsValid);
        Assert.False(service.ValidatePrepaid(request, context with { Bill = Bill with { Outstanding = 99 } }, Owner).IsValid);
        Assert.False(service.ValidatePrepaid(request with { BillId = null }, context, Owner).IsValid);
        Assert.True(service.ValidatePrepaid(request with { Type = PrepaidEntryType.Received, BillId = null }, context, Owner).IsValid);
        Assert.False(service.ValidatePrepaid(request, context with { Bill = Bill with { TenancyId = 99 } }, Owner).IsValid);
        Assert.False(service.ValidateDeposit(new(1, DepositEntryType.Refunded, 501, null, Guid.NewGuid()), context, Owner).IsValid);
        Assert.True(service.ValidateDeposit(new(1, DepositEntryType.Refunded, 500, null, Guid.NewGuid()), context, Owner).IsValid);
        Assert.Equal(500, context.DepositBalance);
        Assert.Equal(100, context.PrepaidBalance);
    }

    [Fact]
    public void MaintenanceValidatesMembershipTransitionsAndOptionalResolutionNote()
    {
        var service = new MaintenanceValidationService();
        Assert.True(service.ValidateOpening(new(1, MaintenanceCategory.Plumbing, "Leak"), Tenancy, Tenant).IsValid);
        Assert.False(service.ValidateOpening(new(1, MaintenanceCategory.Plumbing, "Leak"), Tenancy, Owner).IsValid);
        var context = new MaintenanceContext(10, Tenancy, MaintenanceStatus.Open);
        Assert.True(service.ValidateTransition(new(10, MaintenanceStatus.InProgress, null), context, Owner).IsValid);
        Assert.False(service.ValidateTransition(new(10, MaintenanceStatus.Resolved, null), context, Owner).IsValid);
        Assert.True(service.ValidateTransition(new(10, MaintenanceStatus.Resolved, null), context with { Status = MaintenanceStatus.InProgress }, Owner).IsValid);
        Assert.False(service.ValidateTransition(new(10, MaintenanceStatus.Open, null), context with { Status = MaintenanceStatus.Resolved }, Owner).IsValid);
    }

    [Fact]
    public void PendingActivationAndCancellationFollowTheConfirmedWorkflow()
    {
        var service = new TenancyValidationService();
        var context = new TenancyLifecycleContext(Tenancy with { Status = TenancyStatus.Pending }, Today.AddDays(1), false, false);
        Assert.False(service.ValidateActivation(1, context, Owner, Today).Validation.IsValid);
        Assert.True(service.ValidateActivation(1, context with { StartDate = Today }, Owner, Today).Validation.IsValid);
        Assert.False(service.ValidateActivation(1, context with { StartDate = Today, HasOtherActiveTenancy = true }, Owner, Today).Validation.IsValid);
        Assert.Equal(TenancyStatus.Closed, service.ValidatePendingCancellation(1, context, Owner).TargetStatus);
        Assert.False(service.ValidatePendingCancellation(1, context, Tenant).Validation.IsValid);
    }

    [Fact]
    public void LatestClosedTenancyPolicyBlocksReopeningEvenWithBothAcceptances()
    {
        var service = new TenancyValidationService();
        var context = new TenancyLifecycleContext(Tenancy with { Status = TenancyStatus.Closed }, Today.AddDays(1), true, true);
        var agreement = new ReopeningAgreement(5, 1, "Agreed", Tenant.UserId, Owner.UserId, true, true, TenancyStatus.Closed, false);
        var request = new ReopenTenancyRequest(1, 5);
        Assert.Null(service.ValidateReopening(request, context, agreement, Owner, Today).TargetStatus);
        Assert.False(service.ValidateReopening(request, context, agreement with { TenantAccepted = false }, Owner, Today).Validation.IsValid);
        Assert.False(service.ValidateReopening(request, context, agreement with { AlreadyApplied = true }, Owner, Today).Validation.IsValid);
        var formerOwner = service.ValidateReopening(request, context, agreement, Owner with { Role = AccountRole.Tenant }, Today);
        Assert.False(formerOwner.Validation.RequiresDecision);
        Assert.Contains(formerOwner.Validation.Issues, x => x.Code == "currentRole");
        Assert.False(service.ValidateReopening(request, context with { StartDate = Today }, agreement, Owner, Today).Validation.IsValid);
        Assert.Contains(service.ValidateReopening(request,
            context with { StartDate = Today, HasOtherActiveTenancy = false }, agreement, Tenant, Today).Validation.Issues, i => i.Code == "closedReadOnly");
    }

    [Fact]
    public void ClosureValidatesDatesWithoutCreatingSettlementOrProration()
    {
        var service = new TenancyValidationService();
        var context = new TenancyLifecycleContext(Tenancy, Today, false, false);
        Assert.Equal(TenancyStatus.Closed, service.ValidateClosure(new(1, Today), context, Owner).TargetStatus);
        Assert.False(service.ValidateClosure(new(1, Today.AddDays(-1)), context, Owner).Validation.IsValid);
        Assert.False(service.ValidateClosure(new(1, null), context, Owner).Validation.IsValid);
        Assert.Equal(TenancyStatus.Active, context.Tenancy.Status);
    }

    [Fact]
    public void RequiredFieldsAndLengthLimitsRejectWithoutTruncation()
    {
        var property = new PropertyRequest("House", "Address", new string('a', 100), new string('c', 100));
        var properties = new PropertyUnitValidationService();
        Assert.True(properties.ValidateProperty(property, Owner).IsValid);
        Assert.False(properties.ValidateProperty(property with { Area = property.Area + "a" }, Owner).IsValid);
        Assert.False(properties.ValidateProperty(property with { CityTown = " " }, Owner).IsValid);
        var payment = new PaymentValidationService();
        Assert.True(payment.ValidateConfirmation(new(4, new string('n', 500), Guid.NewGuid()), Review, Owner).IsValid);
        Assert.False(payment.ValidateConfirmation(new(4, new string('n', 501), Guid.NewGuid()), Review, Owner).IsValid);
        Assert.False(payment.ValidateSubmission(Claim with { PaymentDate = null }, new(Tenancy, Bill), Tenant).IsValid);
        Assert.False(payment.ValidateSubmission(Claim with { ReferenceNote = new string('r', 121) }, new(Tenancy, Bill), Tenant).IsValid);
        Assert.False(payment.ValidateSubmission(Claim with { Method = (PaymentMethod)99 }, new(Tenancy, Bill), Tenant).IsValid);
        Assert.Equal(100, property.Area!.Length);
    }
}
