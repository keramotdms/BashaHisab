using System.Data;
using BashaHishab.Application.Common;
using BashaHishab.Application.Inquiries;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Inquiries;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class InquiryService(BashaHishabDbContext database, TenancyScope scope) : IInquiryService
{
    private IQueryable<ListingInquiry> Visible(BusinessActor actor) => database.Set<ListingInquiry>().AsNoTracking().Where(i =>
        (actor.Role == AccountRole.Tenant && i.TenantUserId == actor.UserId) || (actor.Role == AccountRole.Landlord &&
        database.Set<RentalListing>().Any(l => l.Id == i.ListingId && database.Set<Unit>().Any(u => u.Id == l.UnitId && database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actor.UserId)))));
    private async Task<InquiryView> ViewAsync(ListingInquiry row, CancellationToken token)
    {
        var listing = await database.Set<RentalListing>().AsNoTracking().SingleAsync(l => l.Id == row.ListingId, token);
        return new(row.Id, row.ListingId, listing.Title, row.Status, listing.Status + " / " + listing.AvailabilityStatus, Convert.ToBase64String(row.RowVersion));
    }
    private async Task<bool> EligibleAsync(RentalListing listing, CancellationToken token) => listing.Status == "Published" && listing.AvailabilityStatus == "Available"
        && listing.AvailableFrom <= scope.Today && !await database.Set<Tenancy>().AnyAsync(t => t.UnitId == listing.UnitId && t.Status == "Active", token);
    public async Task<ModuleResult<ModulePage<InquiryView>>> ListAsync(int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<ModulePage<InquiryView>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<InquiryView>>.Failure(check);
        var query = Visible(actor!);
        var total = await query.LongCountAsync(cancellationToken);
        var rows = await query.OrderByDescending(i => i.Id).Skip((page - 1) * 25).Take(25).ToListAsync(cancellationToken);
        var items = new List<InquiryView>();
        foreach (var row in rows) items.Add(await ViewAsync(row, cancellationToken));
        return ModuleResult<ModulePage<InquiryView>>.Success(new(items, total, page));
    }
    public async Task<ModuleResult<InquiryDetails>> GetAsync(long id, int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<InquiryDetails>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<InquiryDetails>.Failure(check);
        var row = await Visible(actor!).SingleOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (row is null) return ModuleResult<InquiryDetails>.Missing();
        var messages = await (from m in database.Set<InquiryMessage>().AsNoTracking()
                              where m.InquiryId == id
                              join u in database.Users.AsNoTracking() on m.SenderUserId equals u.Id
                              orderby m.SentAt, m.Id
                              select new InquiryMessageView(u.FullName, m.Body, m.SentAt)).Skip((page - 1) * 25).Take(25).ToListAsync(cancellationToken);
        var history = await database.Set<InquiryActivity>().AsNoTracking().Where(h => h.InquiryId == id).OrderBy(h => h.OccurredAt).ThenBy(h => h.Id)
            .Select(h => new ActivityView(h.EventType, h.OccurredAt, h.PreviousStatus, h.NewStatus, null)).Take(250).ToListAsync(cancellationToken);
        return ModuleResult<InquiryDetails>.Success(new(await ViewAsync(row, cancellationToken), messages, history, page,
            await database.Set<InquiryMessage>().LongCountAsync(m => m.InquiryId == id, cancellationToken)));
    }
    public async Task<ModuleResult<long>> CreateAsync(long listingId, string body, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Tenant) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var check = InquiryRules.Body(body);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var preview = await database.Set<RentalListing>().AsNoTracking().SingleOrDefaultAsync(l => l.Id == listingId, cancellationToken);
        if (preview is null) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Tenant) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        await database.Set<Unit>().FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK,HOLDLOCK) WHERE Id={preview.UnitId}").SingleAsync(cancellationToken);
        var listing = await database.Set<RentalListing>().FromSqlInterpolated($"SELECT * FROM dbo.rental_listings WITH (UPDLOCK,HOLDLOCK) WHERE Id={listingId}").SingleAsync(cancellationToken);
        if (!await EligibleAsync(listing, cancellationToken)) return ModuleResult<long>.Failure(ModuleRules.Error("ListingId", "unavailable", "This listing is not currently available for new inquiries.", ValidationIssueKind.BusinessRule));
        var row = new ListingInquiry { ListingId = listingId, TenantUserId = actor!.UserId, Status = "Open", CreatedAt = scope.Now };
        database.Add(row);
        await database.SaveChangesAsync(cancellationToken);
        database.Add(new InquiryMessage { InquiryId = row.Id, SenderUserId = actor.UserId, Body = body, SentAt = scope.Now });
        database.Add(new InquiryActivity { InquiryId = row.Id, EventType = "Created", ActorUserId = actor.UserId, OccurredAt = scope.Now, NewStatus = "Open" });
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(row.Id);
    }
    public Task<ModuleResult<long>> PostAsync(long id, string body, string version, CancellationToken cancellationToken = default) => WriteAsync(id, body, null, version, cancellationToken);
    public Task<ModuleResult<long>> TransitionAsync(long id, bool reopen, string version, CancellationToken cancellationToken = default) => WriteAsync(id, null, reopen, version, cancellationToken);
    private async Task<ModuleResult<long>> WriteAsync(long id, string? body, bool? reopen, string version, CancellationToken token)
    {
        var actor = await scope.ActorAsync(token);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var preview = await Visible(actor!).SingleOrDefaultAsync(i => i.Id == id, token);
        if (preview is null) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        actor = await scope.ActorAsync(token);
        if (!TenancyScope.PartyRole(actor) || !await Visible(actor!).AnyAsync(i => i.Id == id, token)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var listingPreview = await database.Set<RentalListing>().AsNoTracking().SingleAsync(l => l.Id == preview.ListingId, token);
        await database.Set<Unit>().FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK,HOLDLOCK) WHERE Id={listingPreview.UnitId}").SingleAsync(token);
        var listing = await database.Set<RentalListing>().FromSqlInterpolated($"SELECT * FROM dbo.rental_listings WITH (UPDLOCK,HOLDLOCK) WHERE Id={preview.ListingId}").SingleAsync(token);
        var row = await database.Set<ListingInquiry>().FromSqlInterpolated($"SELECT * FROM dbo.listing_inquiries WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").SingleAsync(token);
        var check = ModuleRules.Stale(version, row.RowVersion);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        if (reopen is null)
        {
            check = InquiryRules.Body(body);
            if (!check.IsValid) return ModuleResult<long>.Failure(check);
            if (row.Status != "Open") return ModuleResult<long>.Failure(ModuleRules.Error("Status", "closed", "Reopen this inquiry before posting.", ValidationIssueKind.BusinessRule));
            database.Add(new InquiryMessage { InquiryId = id, SenderUserId = actor!.UserId, Body = body!, SentAt = scope.Now });
            // Update the parent concurrency token without changing the historical creation timestamp.
            database.Entry(row).Property(r => r.Status).IsModified = true;
        }
        else
        {
            var expected = reopen.Value ? "Closed" : "Open";
            if (row.Status != expected || (reopen.Value && !await EligibleAsync(listing, token)))
                return ModuleResult<long>.Failure(ModuleRules.Error("Status", "transition", "This inquiry cannot make the requested transition in the listing's current state.", ValidationIssueKind.BusinessRule));
            var next = reopen.Value ? "Open" : "Closed";
            database.Add(new InquiryActivity { InquiryId = id, ActorUserId = actor!.UserId, EventType = reopen.Value ? "Reopened" : "Closed", PreviousStatus = row.Status, NewStatus = next, OccurredAt = scope.Now });
            row.Status = next;
            row.ClosedAt = reopen.Value ? null : scope.Now;
        }
        await database.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return ModuleResult<long>.Success(id);
    }
}
