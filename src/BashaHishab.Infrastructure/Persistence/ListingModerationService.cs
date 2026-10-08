using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class ListingModerationService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser, TimeProvider clock) : IListingModerationService
{
    private IQueryable<AdminListingSummary> Summaries() =>
        from listing in database.Set<RentalListing>().AsNoTracking()
        join unit in database.Set<Unit>() on listing.UnitId equals unit.Id
        join property in database.Set<Property>() on unit.PropertyId equals property.Id
        join owner in database.Users on property.LandlordId equals owner.Id
        select new AdminListingSummary
        {
            Id = listing.Id,
            Title = listing.Title,
            PropertyName = property.Name,
            UnitLabel = unit.UnitLabel,
            OwnerDisplayName = owner.FullName,
            Status = Enum.Parse<ListingStatus>(listing.Status),
            AdvertisedRent = listing.AdvertisedRent,
            Availability = listing.AvailabilityStatus,
            AvailableFrom = listing.AvailableFrom
        };
    private IQueryable<AdminListingDetails> DetailsQuery(long listingId) =>
        from listing in database.Set<RentalListing>().AsNoTracking().Where(l => l.Id == listingId)
        join unit in database.Set<Unit>() on listing.UnitId equals unit.Id
        join property in database.Set<Property>() on unit.PropertyId equals property.Id
        join owner in database.Users on property.LandlordId equals owner.Id
        select new AdminListingDetails(new AdminListingSummary
        {
            Id = listing.Id,
            Title = listing.Title,
            PropertyName = property.Name,
            UnitLabel = unit.UnitLabel,
            OwnerDisplayName = owner.FullName,
            Status = Enum.Parse<ListingStatus>(listing.Status),
            AdvertisedRent = listing.AdvertisedRent,
            Availability = listing.AvailabilityStatus,
            AvailableFrom = listing.AvailableFrom
        },
            listing.Description, property.Address, property.Area, property.CityTown, unit.PropertyType, unit.Bedrooms, unit.Bathrooms, unit.Size,
            database.Set<ListingAudience>().Where(a => a.ListingId == listing.Id).OrderBy(a => a.Audience).Select(a => a.Audience).ToList(),
            database.Set<ListingImage>().Where(i => i.ListingId == listing.Id).OrderBy(i => i.DisplayOrder).Select(i => new PublicListingImage(i.Id, i.Caption, i.DisplayOrder)).ToList(),
            Convert.ToBase64String(listing.RowVersion));
    private IQueryable<ModerationEvent> HistoryRows(long listingId) => database.Set<ModerationEvent>().AsNoTracking()
        .Where(e => e.ListingId == listingId).OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id);
    private IQueryable<Unit> LockedUnit(long unitId) => database.Set<Unit>()
        .FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK, HOLDLOCK) WHERE Id = {unitId}").AsNoTracking();
    private IQueryable<RentalListing> LockedListing(long listingId, long unitId) => database.Set<RentalListing>()
        .FromSqlInterpolated($"SELECT * FROM dbo.rental_listings WITH (UPDLOCK, HOLDLOCK) WHERE Id = {listingId}").AsNoTracking().Where(l => l.UnitId == unitId);

    public async Task<ListingModerationResult<AdminListingPage>> ListAsync(DraftPageRequest query, CancellationToken cancellationToken = default)
    {
        var access = ListingModerationRules.Access(await currentUser.GetActorAsync(cancellationToken));
        if (!access.IsValid) return Failed<AdminListingPage>(access);
        var check = DraftRules.Page(query);
        if (!check.IsValid) return Failed<AdminListingPage>(check);
        var rows = Summaries();
        var total = await rows.LongCountAsync(cancellationToken);
        var items = await rows.OrderBy(l => l.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);
        return Success(new AdminListingPage(items, total, query));
    }
    public async Task<ListingModerationResult<AdminListingDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default)
    {
        var access = ListingModerationRules.Access(await currentUser.GetActorAsync(cancellationToken));
        if (!access.IsValid) return Failed<AdminListingDetails>(access);
        var detail = await DetailsQuery(listingId).SingleOrDefaultAsync(cancellationToken);
        return detail is null ? Missing<AdminListingDetails>() : Success(detail);
    }
    public async Task<ListingModerationResult<ListingModerationHistoryPage>> HistoryAsync(long listingId, DraftPageRequest query, CancellationToken cancellationToken = default)
    {
        var access = ListingModerationRules.Access(await currentUser.GetActorAsync(cancellationToken));
        if (!access.IsValid) return Failed<ListingModerationHistoryPage>(access);
        var check = DraftRules.Page(query);
        if (!check.IsValid) return Failed<ListingModerationHistoryPage>(check);
        if (!await database.Set<RentalListing>().AnyAsync(l => l.Id == listingId, cancellationToken)) return Missing<ListingModerationHistoryPage>();
        var rows = HistoryRows(listingId);
        var total = await rows.LongCountAsync(cancellationToken);
        var items = await rows.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(e => new ListingModerationHistory(e.Id, e.Action, e.Reason, e.PreviousStatus, e.NewStatus, e.ModeratorUserId, e.OccurredAt)).ToListAsync(cancellationToken);
        return Success(new ListingModerationHistoryPage(listingId, items, total, query));
    }
    public Task<ListingModerationResult<ListingModerated>> HideAsync(long listingId, ListingModerationRequest request, CancellationToken cancellationToken = default) =>
        ChangeAsync(listingId, request, ListingModerationCommand.Hide, cancellationToken);
    public Task<ListingModerationResult<ListingModerated>> RestoreAsync(long listingId, ListingModerationRequest request, CancellationToken cancellationToken = default) =>
        ChangeAsync(listingId, request, ListingModerationCommand.Restore, cancellationToken);
    private async Task<ListingModerationResult<ListingModerated>> ChangeAsync(long listingId, ListingModerationRequest request, ListingModerationCommand command, CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = ListingModerationRules.Access(actor);
        if (!access.IsValid) return Failed<ListingModerated>(access);
        if (DraftRules.DecodeVersion(request.ExpectedVersion) is null)
            return Failed<ListingModerated>(new([new("ExpectedVersion", "version", "A valid review version is required.", ValidationIssueKind.Input)]));
        var unitId = await database.Set<RentalListing>().AsNoTracking().Where(l => l.Id == listingId).Select(l => (long?)l.UnitId).SingleOrDefaultAsync(cancellationToken);
        if (unitId is null) return Missing<ListingModerated>();
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await FreshAdminAsync(actor!, cancellationToken);
        access = ListingModerationRules.Access(actor);
        if (!access.IsValid) return Failed<ListingModerated>(access);
        // Common Unit -> Listing serialization order preserves owner/publication writer coordination.
        if (await LockedUnit(unitId.Value).SingleOrDefaultAsync(cancellationToken) is null) return Missing<ListingModerated>();
        var listing = await LockedListing(listingId, unitId.Value).SingleOrDefaultAsync(cancellationToken);
        if (listing is null) return Missing<ListingModerated>();
        var status = Enum.TryParse<ListingStatus>(listing.Status, out var mapped) ? mapped : (ListingStatus)(-1);
        var latest = command == ListingModerationCommand.Restore ? await HistoryRows(listingId).FirstOrDefaultAsync(cancellationToken) : null;
        var review = ListingModerationRules.Review(actor, status, command, request, listing.RowVersion, latest);
        if (!review.IsValid) return Failed<ListingModerated>(review);
        var eventRow = ListingModerationRules.Event(listingId, actor!.UserId, status, command, request.Reason!, clock.GetUtcNow().UtcDateTime);
        var tracked = database.Set<RentalListing>().Local.FirstOrDefault(l => l.Id == listingId);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        database.Attach(listing);
        listing.Status = eventRow.NewStatus!;
        database.Add(eventRow);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failed<ListingModerated>(new([new("ExpectedVersion", "stale", "This listing has changed. Review it before trying again.", ValidationIssueKind.BusinessRule)]));
        }
        return Success(new ListingModerated(listingId, Enum.Parse<ListingStatus>(eventRow.NewStatus!)));
    }
    private async Task<BusinessActor?> FreshAdminAsync(BusinessActor initial, CancellationToken cancellationToken)
    {
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == initial.UserId, cancellationToken);
        if (user is null || !ListingModerationRules.Access(AccountIdentityRules.MapActor(user.Id, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled)).IsValid) return null;
        var tracked = database.Users.Local.FirstOrDefault(u => u.Id == initial.UserId);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        var actor = await currentUser.GetActorAsync(cancellationToken);
        return actor?.UserId == initial.UserId ? actor : null;
    }
    private static ListingModerationResult<T> Success<T>(T data) => new(ListingModerationOutcome.Success, data, new([]));
    private static ListingModerationResult<T> Missing<T>() => new(ListingModerationOutcome.NotFound, default, new([]));
    private static ListingModerationResult<T> Failed<T>(ValidationResult check) => new(
        check.Issues.Any(i => i.Kind == ValidationIssueKind.Forbidden) ? ListingModerationOutcome.Forbidden
        : check.Issues.Any(i => i.Kind == ValidationIssueKind.BusinessRule) ? ListingModerationOutcome.Conflict
        : ListingModerationOutcome.Invalid, default, check);
}
