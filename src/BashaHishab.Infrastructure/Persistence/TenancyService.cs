using System.Data;
using BashaHishab.Application.Common;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class TenancyService(BashaHishabDbContext database, TenancyScope scope, ITenancyValidationService validation) : ITenancyService
{
    public async Task<ModuleResult<TenancyUnit>> PrepareCreationAsync(long unitId, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<TenancyUnit>.Failure(TenancyScope.Forbidden);
        var unit = await (from u in database.Set<Unit>().AsNoTracking()
                          where u.Id == unitId
                          join p in database.Set<Property>() on u.PropertyId equals p.Id
                          where p.LandlordId == actor.UserId
                          select new TenancyUnit(u.Id, p.Name, u.UnitLabel)).SingleOrDefaultAsync(cancellationToken);
        return unit is null ? ModuleResult<TenancyUnit>.Missing() : ModuleResult<TenancyUnit>.Success(unit);
    }
    private IQueryable<TenancySummary> Summaries(BusinessActor actor, IReadOnlyList<long> ids) =>
        from t in scope.Visible(actor).Where(t => ids.Contains(t.Id))
        join u in database.Set<Unit>() on t.UnitId equals u.Id
        join p in database.Set<Property>() on u.PropertyId equals p.Id
        select new TenancySummary(t.Id, p.Name, u.UnitLabel, t.Status, t.StartDate, t.EndDate, t.AgreedRent, t.BillingDay, Convert.ToBase64String(t.RowVersion));
    public async Task<ModuleResult<ModulePage<TenancySummary>>> ListAsync(int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<ModulePage<TenancySummary>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<TenancySummary>>.Failure(check);
        var total = await scope.Visible(actor!).LongCountAsync(cancellationToken);
        // Filter/order entities before projection to preserve EF translation.
        var ids = await scope.Visible(actor!).OrderByDescending(t => t.Id).Skip((page - 1) * 25).Take(25).Select(t => t.Id).ToListAsync(cancellationToken);
        var rows = await Summaries(actor!, ids).ToListAsync(cancellationToken);
        return ModuleResult<ModulePage<TenancySummary>>.Success(new(rows.OrderByDescending(t => t.Id).ToList(), total, page));
    }
    public async Task<ModuleResult<TenancyDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<TenancyDetails>.Failure(TenancyScope.Forbidden);
        if (!await scope.Visible(actor!).AnyAsync(t => t.Id == id, cancellationToken)) return ModuleResult<TenancyDetails>.Missing();
        var row = await Summaries(actor!, [id]).SingleAsync(cancellationToken);
        var history = await database.Set<TenancyActivity>().AsNoTracking().Where(h => h.TenancyId == id).OrderBy(h => h.OccurredAt).ThenBy(h => h.Id)
            .Select(h => new ActivityView(h.EventType, h.OccurredAt, h.PreviousStatus, h.NewStatus, h.Reason)).Take(250).ToListAsync(cancellationToken);
        return ModuleResult<TenancyDetails>.Success(new(row, history));
    }
    public async Task<ModuleResult<long>> TransitionAsync(long id, TenancyCommand command, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        if (!await scope.Visible(actor).AnyAsync(t => t.Id == id, cancellationToken)) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(id, null, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var row = await database.Set<Tenancy>().SingleAsync(t => t.Id == id, cancellationToken);
        var check = ModuleRules.Stale(command.ExpectedVersion, row.RowVersion);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var context = await scope.ContextAsync(id, cancellationToken);
        var other = await database.Set<Tenancy>().AnyAsync(t => t.UnitId == row.UnitId && t.Id != id && t.Status == "Active", cancellationToken);
        var lifecycle = new TenancyLifecycleContext(context!, row.StartDate, other, false);
        var result = command.Command switch
        {
            "activate" => validation.ValidateActivation(id, lifecycle, actor!, scope.Today),
            "cancel" => validation.ValidatePendingCancellation(id, lifecycle, actor!),
            "close" => validation.ValidateClosure(new(id, command.EndDate), lifecycle, actor!),
            _ => new TenancyTransitionResponse(ModuleRules.Error("Command", "command", "Choose an approved lifecycle action."), null)
        };
        if (!result.Validation.IsValid) return ModuleResult<long>.Failure(result.Validation);
        var before = row.Status;
        row.Status = result.TargetStatus!.Value.ToString();
        row.ClosedAt = row.Status == "Closed" ? scope.Now : null;
        if (command.Command == "close") row.EndDate = command.EndDate;
        database.Add(new TenancyActivity
        {
            TenancyId = id,
            ActorUserId = actor!.UserId,
            OccurredAt = scope.Now,
            EventType = command.Command == "activate" ? "Activated" : command.Command == "cancel" ? "PendingCancelled" : "Closed",
            PreviousStatus = before,
            NewStatus = row.Status,
            StartDate = row.StartDate,
            EndDate = row.EndDate
        });
        if (row.Status == "Active")
        {
            var listings = await database.Set<RentalListing>().Where(l => l.UnitId == row.UnitId && l.Status == "Published").ToListAsync(cancellationToken);
            foreach (var listing in listings)
            {
                listing.Status = "Closed";
                database.Add(new ListingActivity { ListingId = listing.Id, EventType = "Closed", ActorUserId = actor.UserId, OccurredAt = scope.Now, PreviousStatus = "Published", NewStatus = "Closed" });
            }
        }
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(id);
    }
    public async Task<ModuleResult<long>> CreateAsync(CreateTenancyRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var check = TenancyCreationRules.Validate(request);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor) || actor!.Role != AccountRole.Landlord) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var unit = await database.Set<Unit>().FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK,HOLDLOCK) WHERE Id={request.UnitId}")
            .Where(u => database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actor.UserId)).SingleOrDefaultAsync(cancellationToken);
        if (unit is null) return ModuleResult<long>.Missing();
        var tenant = await database.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == request.TenantId && u.PrimaryRole == "tenant" && u.IsEnabled, cancellationToken);
        if (tenant is null) return ModuleResult<long>.Failure(ModuleRules.Error("TenantId", "tenant", "Select an existing enabled Tenant account."));
        var status = request.StartDate!.Value > scope.Today ? "Pending" : "Active";
        if (status == "Active" && await database.Set<Tenancy>().AnyAsync(t => t.UnitId == unit.Id && t.Status == "Active", cancellationToken))
            return ModuleResult<long>.Failure(ModuleRules.Error("UnitId", "occupied", "This unit already has an Active tenancy.", ValidationIssueKind.BusinessRule));
        var tenancy = new Tenancy
        {
            UnitId = unit.Id,
            TenantId = tenant.Id,
            StartDate = request.StartDate.Value,
            AgreedRent = request.AgreedRent!.Value,
            BillingDay = (byte)request.BillingDay,
            Status = status,
            CreatedAt = scope.Now
        };
        database.Add(tenancy);
        await database.SaveChangesAsync(cancellationToken);
        database.Add(new TenancyActivity { TenancyId = tenancy.Id, EventType = "Created", ActorUserId = actor.UserId, OccurredAt = scope.Now, NewStatus = status, StartDate = tenancy.StartDate });
        if (status == "Active")
        {
            var listings = await database.Set<RentalListing>().Where(l => l.UnitId == unit.Id && l.Status == "Published").ToListAsync(cancellationToken);
            foreach (var listing in listings)
            {
                listing.Status = "Closed";
                database.Add(new ListingActivity { ListingId = listing.Id, EventType = "Closed", ActorUserId = actor.UserId, OccurredAt = scope.Now, PreviousStatus = "Published", NewStatus = "Closed" });
            }
        }
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(tenancy.Id);
    }
}
