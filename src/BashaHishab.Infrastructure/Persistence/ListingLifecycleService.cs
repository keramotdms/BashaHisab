using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class ListingLifecycleService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser, TimeProvider clock) : IListingLifecycleService
{
    private IQueryable<RentalListing> Owned(string actorId) => database.Set<RentalListing>().AsNoTracking()
        .Where(l => database.Set<Unit>().Any(u => u.Id == l.UnitId && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actorId)));
    private IQueryable<OwnerListingState> Summaries(string actorId) =>
        from listing in Owned(actorId)
        join unit in database.Set<Unit>().AsNoTracking() on listing.UnitId equals unit.Id
        join property in database.Set<Property>().AsNoTracking() on unit.PropertyId equals property.Id
        select new OwnerListingState { Id = listing.Id, Title = listing.Title, PropertyName = property.Name, UnitLabel = unit.UnitLabel, Status = Enum.Parse<ListingStatus>(listing.Status) };
    private IQueryable<OwnerListingStateDetails> DetailsQuery(long listingId, string actorId) =>
        from listing in Owned(actorId).Where(l => l.Id == listingId)
        join unit in database.Set<Unit>().AsNoTracking() on listing.UnitId equals unit.Id
        join property in database.Set<Property>().AsNoTracking() on unit.PropertyId equals property.Id
        select new OwnerListingStateDetails(new OwnerListingState
        {
            Id = listing.Id,
            Title = listing.Title,
            PropertyName = property.Name,
            UnitLabel = unit.UnitLabel,
            Status = Enum.Parse<ListingStatus>(listing.Status)
        }, Convert.ToBase64String(listing.RowVersion), listing.Status == "Hidden" ? database.Set<ModerationEvent>().Where(e => e.ListingId == listing.Id && e.Action == "Hide")
            .OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id).Select(e => e.Reason).FirstOrDefault() : null);
    private IQueryable<Unit> LockedOwnedUnit(long unitId, string actorId) => database.Set<Unit>()
        .FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK, HOLDLOCK) WHERE Id = {unitId}").AsNoTracking()
        .Where(u => database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actorId));
    private IQueryable<RentalListing> LockedListing(long listingId, long unitId) => database.Set<RentalListing>()
        .FromSqlInterpolated($"SELECT * FROM dbo.rental_listings WITH (UPDLOCK, HOLDLOCK) WHERE Id = {listingId}")
        .AsNoTracking().Where(l => l.UnitId == unitId);

    public async Task<ListingLifecycleResult<OwnerListingStatePage>> ListAsync(DraftPageRequest query, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<OwnerListingStatePage>(access);
        var check = DraftRules.Page(query);
        if (!check.IsValid) return Failed<OwnerListingStatePage>(check);
        var rows = Summaries(actor!.UserId);
        var total = await rows.LongCountAsync(cancellationToken);
        var items = await rows.OrderBy(l => l.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);
        return Success(new OwnerListingStatePage(items, total, query));
    }
    public async Task<ListingLifecycleResult<OwnerListingStateDetails>> GetAsync(long listingId, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<OwnerListingStateDetails>(access);
        var detail = await DetailsQuery(listingId, actor!.UserId).SingleOrDefaultAsync(cancellationToken);
        return detail is null ? Missing<OwnerListingStateDetails>() : Success(detail);
    }
    public Task<ListingLifecycleResult<ListingTransition>> PauseAsync(long listingId, ListingLifecycleRequest request, CancellationToken cancellationToken = default) =>
        TransitionAsync(listingId, request, OwnerListingCommand.Pause, cancellationToken);
    public Task<ListingLifecycleResult<ListingTransition>> CloseAsync(long listingId, ListingLifecycleRequest request, CancellationToken cancellationToken = default) =>
        TransitionAsync(listingId, request, OwnerListingCommand.Close, cancellationToken);

    private async Task<ListingLifecycleResult<ListingTransition>> TransitionAsync(long listingId, ListingLifecycleRequest request,
        OwnerListingCommand command, CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<ListingTransition>(access);
        if (DraftRules.DecodeVersion(request.ExpectedVersion) is null)
            return Failed<ListingTransition>(new([new("ExpectedVersion", "version", "A valid review version is required.", ValidationIssueKind.Input)]));
        var unitId = await Owned(actor!.UserId).Where(l => l.Id == listingId).Select(l => (long?)l.UnitId).SingleOrDefaultAsync(cancellationToken);
        if (unitId is null) return Missing<ListingTransition>();
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await FreshWriterAsync(actor, cancellationToken);
        access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed<ListingTransition>(access);
        // Same account -> Unit -> Listing order as publication and future Active-tenancy writers.
        var unit = await LockedOwnedUnit(unitId.Value, actor!.UserId).SingleOrDefaultAsync(cancellationToken);
        if (unit is null) return Missing<ListingTransition>();
        var listing = await LockedListing(listingId, unit.Id).SingleOrDefaultAsync(cancellationToken);
        if (listing is null) return Missing<ListingTransition>();
        var status = Enum.TryParse<ListingStatus>(listing.Status, out var mapped) ? mapped : (ListingStatus)(-1);
        var review = ListingLifecycleRules.Review(actor, actor.UserId, status, command, request.ExpectedVersion, listing.RowVersion);
        if (!review.IsValid) return Failed<ListingTransition>(review);
        var instant = clock.GetUtcNow().UtcDateTime;
        var activity = ListingLifecycleRules.Event(listingId, actor.UserId, status, command, instant);
        var tracked = database.Set<RentalListing>().Local.FirstOrDefault(l => l.Id == listingId);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        database.Attach(listing);
        listing.Status = activity.NewStatus!;
        database.Add(activity);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failed<ListingTransition>(new([new("ExpectedVersion", "stale", "This listing has changed. Review its current state before trying again.", ValidationIssueKind.BusinessRule)]));
        }
        // No reopening, content/availability writes, media deletion or inquiry/tenancy effects.
        return Success(new ListingTransition(listingId, status, Enum.Parse<ListingStatus>(activity.NewStatus!), instant));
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
    private static ListingLifecycleResult<T> Success<T>(T data) => new(ListingLifecycleOutcome.Success, data, new([]));
    private static ListingLifecycleResult<T> Missing<T>() => new(ListingLifecycleOutcome.NotFound, default, new([]));
    private static ListingLifecycleResult<T> Failed<T>(ValidationResult check) => new(
        check.Issues.Any(i => i.Kind == ValidationIssueKind.Forbidden) ? ListingLifecycleOutcome.Forbidden
        : check.Issues.Any(i => i.Kind == ValidationIssueKind.BusinessRule) ? ListingLifecycleOutcome.Conflict
        : ListingLifecycleOutcome.Invalid, default, check);
}
