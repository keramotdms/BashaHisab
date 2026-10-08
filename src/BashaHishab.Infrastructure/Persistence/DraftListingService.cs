using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class DraftListingService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser,
    IListingValidationService validation, TimeProvider clock) : IDraftListingService
{
    private IQueryable<Unit> OwnedUnits(string userId) => database.Set<Unit>().AsNoTracking()
        .Where(u => database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == userId));

    private IQueryable<RentalListing> OwnedListings(string userId)
    {
        var units = OwnedUnits(userId);
        return database.Set<RentalListing>().Where(l => units.Any(u => u.Id == l.UnitId));
    }

    private IQueryable<DraftUnit> UnitDetails(string userId, long? unitId = null) =>
        from unit in OwnedUnits(userId).Where(unit => !unitId.HasValue || unit.Id == unitId.Value)
        join property in database.Set<Property>() on unit.PropertyId equals property.Id
        select new DraftUnit(unit.Id, property.Name, unit.UnitLabel, property.Address, property.Area, property.CityTown,
            unit.PropertyType, unit.Bedrooms, unit.Bathrooms, unit.Size,
            database.Set<Tenancy>().Any(t => t.UnitId == unit.Id && t.Status == "Active"));

    public async Task<DraftResult<DraftUnit>> GetUnitAsync(long unitId, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftUnit>(access);
        if (unitId <= 0) return Missing<DraftUnit>();
        var unit = await UnitDetails(actor!.UserId, unitId).SingleOrDefaultAsync(cancellationToken);
        return unit is null ? Missing<DraftUnit>() : Success(unit);
    }

    public async Task<DraftResult<DraftPage>> ListAsync(DraftPageRequest query, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftPage>(access);
        var check = DraftRules.Page(query);
        if (!check.IsValid) return Failed<DraftPage>(check);
        var drafts = OwnedListings(actor!.UserId).AsNoTracking().Where(l => l.Status == "Draft");
        var total = await drafts.LongCountAsync(cancellationToken);
        var rows = await (from listing in drafts
                          join unit in database.Set<Unit>() on listing.UnitId equals unit.Id
                          join property in database.Set<Property>() on unit.PropertyId equals property.Id
                          orderby listing.Id
                          select new DraftSummary(listing.Id, unit.Id, listing.Title, listing.AdvertisedRent, property.Name,
                              unit.UnitLabel, listing.AvailabilityStatus, listing.AvailableFrom, listing.CreatedAt))
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);
        return Success(new DraftPage(rows, total, query));
    }

    public async Task<DraftResult<DraftDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftDetails>(access);
        var listing = await OwnedListings(actor!.UserId).AsNoTracking()
            .SingleOrDefaultAsync(l => l.Id == listingId && l.Status == "Draft", cancellationToken);
        if (listing is null) return Missing<DraftDetails>();
        var unit = await UnitDetails(actor.UserId, listing.UnitId).SingleAsync(cancellationToken);
        var audiences = await database.Set<ListingAudience>().AsNoTracking().Where(a => a.ListingId == listing.Id)
            .OrderBy(a => a.Audience).Select(a => a.Audience).ToListAsync(cancellationToken);
        return Success(new DraftDetails(listing.Id, unit, listing.Title, listing.Description, listing.AdvertisedRent,
            DraftRules.ReadAvailability(listing.AvailabilityStatus), listing.AvailableFrom,
            audiences.Select(DraftRules.ReadAudience).ToArray(), listing.CreatedAt, Convert.ToBase64String(listing.RowVersion)));
    }

    public async Task<DraftResult<DraftSaved>> CreateAsync(ListingRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftSaved>(access);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await FreshWriterAsync(actor!, cancellationToken);
        access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftSaved>(access);
        var unit = await UnitDetails(actor!.UserId, request.UnitId).SingleOrDefaultAsync(cancellationToken);
        if (unit is null) return Missing<DraftSaved>();
        var context = new ListingContext(unit.UnitId, actor.UserId, ListingStatus.Draft, unit.IsOccupied, false);
        var details = validation.ValidateDetails(request, context, actor);
        if (!details.IsValid) return Failed<DraftSaved>(details);
        var eligibility = DraftRules.Create(context);
        if (!eligibility.IsValid) return Failed<DraftSaved>(eligibility);
        var instant = clock.GetUtcNow().UtcDateTime;
        var listing = new RentalListing { UnitId = unit.UnitId, Status = "Draft", CreatedAt = instant, PublishedAt = null };
        Apply(listing, request);
        database.Add(listing);
        // Identity is generated first; all children and history still share this transaction.
        await database.SaveChangesAsync(cancellationToken);
        database.AddRange(request.Audiences!.Select(a => new ListingAudience { ListingId = listing.Id, Audience = DraftRules.AudienceValue(a) }));
        var activity = DraftRules.Creation(actor, instant).Activity;
        activity.ListingId = listing.Id;
        database.Add(activity);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Success(new DraftSaved(listing.Id));
    }

    public async Task<DraftResult<DraftSaved>> UpdateAsync(long listingId, DraftUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftSaved>(access);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await FreshWriterAsync(actor!, cancellationToken);
        access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<DraftSaved>(access);
        var listing = await OwnedListings(actor!.UserId).SingleOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (listing is null) return Missing<DraftSaved>();
        // Never turn another lifecycle state into Draft or accept a client-selected unit.
        var update = DraftRules.Update(Enum.TryParse<ListingStatus>(listing.Status, out var status) ? status : (ListingStatus)(-1),
            request.ExpectedVersion, listing.RowVersion);
        if (!update.IsValid) return Failed<DraftSaved>(update);
        var input = new ListingRequest(listing.UnitId, request.Title, request.Description, request.AdvertisedRent,
            request.Availability, request.AvailableFrom, request.Audiences);
        var details = validation.ValidateDetails(input, new(listing.UnitId, actor.UserId, ListingStatus.Draft, false, false), actor);
        if (!details.IsValid) return Failed<DraftSaved>(details);
        var existing = await database.Set<ListingAudience>().Where(a => a.ListingId == listing.Id).ToListAsync(cancellationToken);
        var desired = request.Audiences!.Select(DraftRules.AudienceValue).ToHashSet(StringComparer.Ordinal);
        database.RemoveRange(existing.Where(a => !desired.Contains(a.Audience)));
        var present = existing.Select(a => a.Audience).ToHashSet(StringComparer.Ordinal);
        database.AddRange(desired.Except(present).Select(a => new ListingAudience { ListingId = listing.Id, Audience = a }));
        Apply(listing, input);
        // Touch the parent even for audience-only edits so rowversion guards the complete Draft.
        database.Entry(listing).Property(l => l.Title).IsModified = true;
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failed<DraftSaved>(new([new("ExpectedVersion", "stale", "This Draft has changed. Reload before saving.", ValidationIssueKind.BusinessRule)]));
        }
        return Success(new DraftSaved(listing.Id));
    }

    private static void Apply(RentalListing listing, ListingRequest input)
    {
        listing.Title = input.Title!;
        listing.Description = input.Description!;
        listing.AdvertisedRent = input.AdvertisedRent!.Value;
        listing.AvailabilityStatus = DraftRules.AvailabilityValue(input.Availability);
        listing.AvailableFrom = input.AvailableFrom;
    }

    private async Task<BusinessActor?> FreshWriterAsync(BusinessActor initial, CancellationToken cancellationToken)
    {
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == initial.UserId, cancellationToken);
        if (user is null || !DraftRules.Access(AccountIdentityRules.MapActor(user.Id, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled)).IsValid) return null;
        var tracked = database.Users.Local.FirstOrDefault(u => u.Id == initial.UserId);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        var actor = await currentUser.GetActorAsync(cancellationToken);
        return actor?.UserId == initial.UserId ? actor : null;
    }

    private static DraftResult<T> Success<T>(T data) => new(DraftOutcome.Success, data, new([]));
    private static DraftResult<T> Missing<T>() => new(DraftOutcome.NotFound, default, new([]));
    private static DraftResult<T> Failed<T>(ValidationResult check) => new(
        check.Issues.Any(i => i.Kind == ValidationIssueKind.Forbidden) ? DraftOutcome.Forbidden
        : check.Issues.Any(i => i.Kind == ValidationIssueKind.BusinessRule && i.Code is "stale" or "state" or "occupied") ? DraftOutcome.Conflict
        : DraftOutcome.Invalid, default, check);
}
