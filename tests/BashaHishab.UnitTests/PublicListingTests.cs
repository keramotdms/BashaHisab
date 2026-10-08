using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class PublicListingTests
{
    [Theory]
    [InlineData(0, 25)]
    [InlineData(-1, 25)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void UnsafePageRequestsAreRejected(int page, int pageSize) =>
        Assert.False(PublicListingRules.Validate(new(Page: page, PageSize: pageSize)).IsValid);

    [Fact]
    public void OptionalFiltersAndHighestIntCountsHaveNoInventedBusinessMaximum()
    {
        Assert.True(PublicListingRules.Validate(new()).IsValid);
        Assert.True(PublicListingRules.Validate(new(Bedrooms: int.MaxValue, Bathrooms: int.MaxValue)).IsValid);
        Assert.True(PublicListingRules.Validate(new(MinPrice: 0m, MaxPrice: 9999999999.99m)).IsValid);
    }

    [Fact]
    public void MoneyRangePrecisionAndRoomCountsAreValidated()
    {
        foreach (var query in new[] { new PublicListingQuery(MinPrice: -1), new(MinPrice: 0.001m), new(MaxPrice: 10000000000m),
            new(MinPrice: 200, MaxPrice: 100), new(Bedrooms: 0), new(Bathrooms: -1), new(Audience: (ListingAudienceType)99) })
            Assert.False(PublicListingRules.Validate(query).IsValid);
    }

    [Fact]
    public void SearchTextIsBoundedAndNormalizedWithoutChangingStoredPropertyType()
    {
        Assert.False(PublicListingRules.Validate(new(Location: new string('x', 101))).IsValid);
        Assert.False(PublicListingRules.Validate(new(PropertyType: new string('x', 101))).IsValid);
        var query = PublicListingRules.Normalize(new(Location: " Dhaka ", PropertyType: "   "));
        Assert.Equal("Dhaka", query.Location);
        Assert.Null(query.PropertyType);
        Assert.True(PublicListingRules.Validate(new(Location: "%' OR 1=1 --", PropertyType: "[_]")).IsValid);
    }

    [Theory]
    [InlineData("2026-10-05T17:59:59Z", 5)]
    [InlineData("2026-10-05T18:00:00Z", 6)]
    public void AvailabilityUsesDhakaCalendarDateAtMidnightBoundary(string instant, int day) =>
        Assert.Equal(new DateOnly(2026, 10, day), PublicListingRules.BusinessDate(DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Paused)]
    [InlineData(ListingStatus.Closed)]
    [InlineData(ListingStatus.Hidden)]
    public void NonPublishedStatesAreNotPublicEvenWhenAvailable(ListingStatus status) =>
        Assert.False(new ListingValidationService().GetPublicVisibility(new(status, ListingAvailability.Available, new(2026, 10, 5), false), new(2026, 10, 5)).IsVisible);

    [Fact]
    public void PublicEligibilityRequiresVacancyAvailableAndEffectiveDate()
    {
        var validator = new ListingValidationService();
        var available = new PublicListingContext(ListingStatus.Published, ListingAvailability.Available, new(2026, 10, 5), false);
        var date = new DateOnly(2026, 10, 5);
        Assert.True(validator.GetPublicVisibility(available, date).IsVisible);
        Assert.False(validator.GetPublicVisibility(available with { HasActiveTenancy = true }, date).IsVisible);
        Assert.False(validator.GetPublicVisibility(available with { Availability = ListingAvailability.NotAvailable }, date).IsVisible);
        Assert.False(validator.GetPublicVisibility(available with { AvailableFrom = null }, date).IsVisible);
        Assert.False(validator.GetPublicVisibility(available with { AvailableFrom = date.AddDays(1) }, date).IsVisible);
    }

    [Fact]
    public void PublicDtosHaveOnlyApprovedFieldsAndNoContactOrRelationshipIdentifiers()
    {
        Assert.Equal(new[] { "Id", "Title", "Area", "CityTown", "AdvertisedRent", "PropertyType", "Bedrooms", "Bathrooms", "Size", "AvailableFrom", "CoverImage" },
            typeof(PublicListingCard).GetProperties().Select(p => p.Name));
        Assert.Equal(new[] { "Id", "Title", "Description", "Address", "Area", "CityTown", "AdvertisedRent", "PropertyType", "Bedrooms", "Bathrooms", "Size",
            "AvailabilityStatus", "AvailableFrom", "OwnerDisplayName", "Audiences", "Images" }.Order(), typeof(PublicListingDetails).GetProperties().Select(p => p.Name).Order());
    }
}
