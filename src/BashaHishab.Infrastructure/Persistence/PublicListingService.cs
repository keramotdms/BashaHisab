using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class PublicListingService(BashaHishabDbContext database, TimeProvider clock) : IPublicListingService
{
    private IQueryable<RentalListing> EligibleListings(DateOnly businessDate) => database.Set<RentalListing>().AsNoTracking()
        .Where(l => l.Status == "Published" && l.AvailabilityStatus == "Available"
            && l.AvailableFrom.HasValue && l.AvailableFrom <= businessDate
            && !database.Set<Tenancy>().Any(t => t.UnitId == l.UnitId && t.Status == "Active"));

    private IQueryable<PublicListingCard> Cards(PublicListingQuery query, DateOnly businessDate)
    {
        var rows = from listing in EligibleListings(businessDate)
                   join unit in database.Set<Unit>() on listing.UnitId equals unit.Id
                   join property in database.Set<Property>() on unit.PropertyId equals property.Id
                   select new { Listing = listing, Unit = unit, Property = property };
        if (query.Location is { } location)
            rows = rows.Where(x => EF.Functions.Collate(x.Property.Area, "Latin1_General_100_CI_AS").Contains(location)
                || EF.Functions.Collate(x.Property.CityTown, "Latin1_General_100_CI_AS").Contains(location));
        if (query.MinPrice is { } min) rows = rows.Where(x => x.Listing.AdvertisedRent >= min);
        if (query.MaxPrice is { } max) rows = rows.Where(x => x.Listing.AdvertisedRent <= max);
        if (query.Bedrooms is { } bedrooms) rows = rows.Where(x => x.Unit.Bedrooms == bedrooms);
        if (query.Bathrooms is { } bathrooms) rows = rows.Where(x => x.Unit.Bathrooms == bathrooms);
        if (query.PropertyType is { } propertyType)
            rows = rows.Where(x => x.Unit.PropertyType != null
                && EF.Functions.Collate(x.Unit.PropertyType, "Latin1_General_100_CI_AS").Contains(propertyType));
        if (query.Audience is { } audience)
        {
            var stored = DraftRules.AudienceValue(audience);
            rows = rows.Where(x => database.Set<ListingAudience>().Any(a => a.ListingId == x.Listing.Id && a.Audience == stored));
        }
        return rows.Select(x => new PublicListingCard
        {
            Id = x.Listing.Id,
            Title = x.Listing.Title,
            Area = x.Property.Area,
            CityTown = x.Property.CityTown,
            AdvertisedRent = x.Listing.AdvertisedRent,
            PropertyType = x.Unit.PropertyType,
            Bedrooms = x.Unit.Bedrooms,
            Bathrooms = x.Unit.Bathrooms,
            Size = x.Unit.Size,
            AvailableFrom = x.Listing.AvailableFrom!.Value,
            CoverImage = database.Set<ListingImage>().Where(i => i.ListingId == x.Listing.Id).OrderBy(i => i.DisplayOrder)
                .Select(i => new PublicListingImage(i.Id, i.Caption, i.DisplayOrder)).FirstOrDefault()
        });
    }

    private IQueryable<PublicListingDetails> Details(long listingId, DateOnly businessDate) =>
        from listing in EligibleListings(businessDate)
        join unit in database.Set<Unit>() on listing.UnitId equals unit.Id
        join property in database.Set<Property>() on unit.PropertyId equals property.Id
        join owner in database.Users on property.LandlordId equals owner.Id
        where listing.Id == listingId
        select new PublicListingDetails(listing.Id, listing.Title, listing.Description, property.Address, property.Area,
            property.CityTown, listing.AdvertisedRent, unit.PropertyType, unit.Bedrooms, unit.Bathrooms, unit.Size,
            listing.AvailabilityStatus, listing.AvailableFrom!.Value, owner.FullName,
            database.Set<ListingAudience>().Where(a => a.ListingId == listing.Id).OrderBy(a => a.Audience)
                .Select(a => a.Audience == "Bachelor" ? ListingAudienceType.Bachelor
                    : a.Audience == "Sub-let" ? ListingAudienceType.SubLet
                    : a.Audience == "Small Family" ? ListingAudienceType.SmallFamily
                    : a.Audience == "Large Family" ? ListingAudienceType.LargeFamily : (ListingAudienceType)(-1)).ToList())
        {
            Images = database.Set<ListingImage>().Where(i => i.ListingId == listing.Id).OrderBy(i => i.DisplayOrder)
                .Select(i => new PublicListingImage(i.Id, i.Caption, i.DisplayOrder)).ToList()
        };

    public async Task<PublicListingResult<PublicListingPage>> BrowseAsync(PublicListingQuery query, CancellationToken cancellationToken = default)
    {
        var check = PublicListingRules.Validate(query);
        if (!check.IsValid) return new(PublicListingOutcome.Invalid, null, check);
        query = PublicListingRules.Normalize(query);
        var cards = Cards(query, PublicListingRules.BusinessDate(clock.GetUtcNow()));
        var count = await cards.LongCountAsync(cancellationToken);
        var items = await cards.OrderBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);
        return new(PublicListingOutcome.Success, new(items, count, query), new([]));
    }

    public async Task<PublicListingResult<PublicListingDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default)
    {
        if (listingId <= 0) return new(PublicListingOutcome.NotFound, null, new([]));
        var businessDate = PublicListingRules.BusinessDate(clock.GetUtcNow());
        var detail = await Details(listingId, businessDate).SingleOrDefaultAsync(cancellationToken);
        if (detail is null) return new(PublicListingOutcome.NotFound, null, new([]));
        return new(PublicListingOutcome.Success, detail, new([]));
    }
}
