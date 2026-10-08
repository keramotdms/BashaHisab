using System.Data;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class ListingPublicationService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser,
    IListingValidationService validation, TimeProvider clock) : IListingPublicationService
{
    private IQueryable<RentalListing> OwnedListings(string actorId) => database.Set<RentalListing>().AsNoTracking()
        .Where(l => database.Set<Unit>().Any(u => u.Id == l.UnitId
            && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actorId)));

    // The unit is the common anchor for Published-listing and future Active-tenancy writers.
    // These are parameterized EF queries against the existing SQL Server schema.
    private IQueryable<Unit> LockedOwnedUnit(long unitId, string actorId) => database.Set<Unit>()
        .FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK, HOLDLOCK) WHERE Id = {unitId}").AsNoTracking()
        .Where(u => database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actorId));

    private IQueryable<RentalListing> LockedListing(long listingId, long unitId) => database.Set<RentalListing>()
        .FromSqlInterpolated($"SELECT * FROM dbo.rental_listings WITH (UPDLOCK, HOLDLOCK) WHERE Id = {listingId}")
        .AsNoTracking().Where(l => l.UnitId == unitId);

    public async Task<PublicationResult> PublishAsync(long listingId, PublishListingRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed(access);
        if (DraftRules.DecodeVersion(request.ExpectedVersion) is null)
            return Failed(new([new("ExpectedVersion", "version", "A valid review version is required.", ValidationIssueKind.Input)]));

        // Locate only an authorized unit before the transaction. This is not authoritative state;
        // unit membership, listing state/content, version and eligibility are re-read under locks.
        var unitId = await OwnedListings(actor!.UserId).Where(l => l.Id == listingId)
            .Select(l => (long?)l.UnitId).SingleOrDefaultAsync(cancellationToken);
        if (unitId is null) return Missing();

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await FreshWriterAsync(actor, cancellationToken);
        access = DraftRules.Access(actor);
        if (!access.IsValid) return Failed(access);
        // Lock order: current account authorization read -> Unit update lock -> Listing update lock
        // -> Active-tenancy/Published-listing ranges -> audiences -> update/event.
        var unit = await LockedOwnedUnit(unitId.Value, actor!.UserId).SingleOrDefaultAsync(cancellationToken);
        if (unit is null) return Missing();
        var listing = await LockedListing(listingId, unit.Id).SingleOrDefaultAsync(cancellationToken);
        if (listing is null) return Missing();
        var status = Enum.TryParse<ListingStatus>(listing.Status, out var mapped) ? mapped : (ListingStatus)(-1);
        var review = ListingPublicationRules.Review(status, request.ExpectedVersion, listing.RowVersion);
        if (!review.IsValid) return Failed(review);
        var occupied = await database.Set<Tenancy>().AnyAsync(t => t.UnitId == unit.Id && t.Status == "Active", cancellationToken);
        var competing = await database.Set<RentalListing>().AnyAsync(l => l.UnitId == unit.Id && l.Id != listing.Id && l.Status == "Published", cancellationToken);
        var audienceValues = await database.Set<ListingAudience>().AsNoTracking().Where(a => a.ListingId == listing.Id)
            .Select(a => a.Audience).ToListAsync(cancellationToken);
        var input = new ListingRequest(unit.Id, listing.Title, listing.Description, listing.AdvertisedRent,
            DraftRules.ReadAvailability(listing.AvailabilityStatus), listing.AvailableFrom, audienceValues.Select(DraftRules.ReadAudience).ToArray());
        var publication = validation.ValidatePublish(input, new(unit.Id, actor.UserId, status, occupied, competing), actor);
        if (!publication.IsValid) return Failed(publication);

        var instant = clock.GetUtcNow().UtcDateTime;
        var trackedListing = database.Set<RentalListing>().Local.FirstOrDefault(l => l.Id == listing.Id);
        if (trackedListing is not null) database.Entry(trackedListing).State = EntityState.Detached;
        database.Attach(listing);
        listing.Status = "Published";
        listing.PublishedAt = instant;
        database.Add(ListingPublicationRules.Event(listing.Id, actor.UserId, instant));
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("stale", "This listing has changed. Review the current Draft before publishing.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException sql
            && sql.Number is 2601 or 2627 && sql.Message.Contains("IX_rental_listings_UnitId_Filtered", StringComparison.Ordinal))
        {
            // Structural backstop for any competing writer: failed save/event rolls back.
            return Conflict("published", "Another listing for the unit is already Published.");
        }
        // No blind retry. Deadlock/storage/ambiguous commit errors use the existing sanitized handler.
        return new(PublicationOutcome.Success, new(listing.Id, instant), new([]));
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

    private static PublicationResult Missing() => new(PublicationOutcome.NotFound, null, new([]));
    private static PublicationResult Conflict(string code, string message) => Failed(new([new("Status", code, message, ValidationIssueKind.BusinessRule)]));
    private static PublicationResult Failed(ValidationResult result) => new(
        result.Issues.Any(i => i.Kind == ValidationIssueKind.Forbidden) ? PublicationOutcome.Forbidden
        : result.Issues.Any(i => i.Kind == ValidationIssueKind.BusinessRule) ? PublicationOutcome.Conflict
        : PublicationOutcome.Invalid, null, result);
}
