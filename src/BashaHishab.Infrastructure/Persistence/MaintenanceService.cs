using System.Data;
using BashaHishab.Application.Common;
using BashaHishab.Application.Maintenance;
using BashaHishab.Application.Tenancies;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class MaintenanceService(BashaHishabDbContext database, TenancyScope scope, IMaintenanceValidationService validation) : IMaintenanceService
{
    private IQueryable<MaintenanceRequest> Visible(BusinessActor actor) => database.Set<MaintenanceRequest>().AsNoTracking()
        .Where(r => scope.Visible(actor).Any(t => t.Id == r.TenancyId));
    private static MaintenanceView View(MaintenanceRequest r) => new(r.Id, r.TenancyId, r.Category, r.Description, r.Status, r.CreatedAt, Convert.ToBase64String(r.RowVersion));
    public async Task<ModuleResult<ModulePage<MaintenanceView>>> ListAsync(int page, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<ModulePage<MaintenanceView>>.Failure(TenancyScope.Forbidden);
        var check = ModuleRules.Page(page);
        if (!check.IsValid) return ModuleResult<ModulePage<MaintenanceView>>.Failure(check);
        var query = Visible(actor!);
        var total = await query.LongCountAsync(cancellationToken);
        var rows = await query.OrderByDescending(r => r.Id).Skip((page - 1) * 25).Take(25).ToListAsync(cancellationToken);
        return ModuleResult<ModulePage<MaintenanceView>>.Success(new(rows.Select(View).ToList(), total, page));
    }
    public async Task<ModuleResult<MaintenanceDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<MaintenanceDetails>.Failure(TenancyScope.Forbidden);
        var row = await Visible(actor!).SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (row is null) return ModuleResult<MaintenanceDetails>.Missing();
        var history = await database.Set<MaintenanceUpdate>().AsNoTracking().Where(h => h.RequestId == id).OrderBy(h => h.CreatedAt).ThenBy(h => h.Id)
            .Select(h => new ActivityView("Status update", h.CreatedAt, h.FromStatus, h.ToStatus, h.Note)).Take(250).ToListAsync(cancellationToken);
        var context = await scope.ContextAsync(row.TenancyId, cancellationToken);
        return ModuleResult<MaintenanceDetails>.Success(new(View(row), history, context!.Status.ToString()));
    }
    public async Task<ModuleResult<long>> OpenAsync(MaintenanceRequestInput request, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        if (!await scope.Visible(actor!).AnyAsync(t => t.Id == request.TenancyId, cancellationToken)) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(request.TenancyId, null, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var context = await scope.ContextAsync(request.TenancyId, cancellationToken);
        var check = validation.ValidateOpening(request, context!, actor!);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var row = new MaintenanceRequest { TenancyId = request.TenancyId, OpenedByUserId = actor!.UserId, Category = request.Category.ToString().ToLowerInvariant(), Description = request.Description!, Status = "open", CreatedAt = scope.Now };
        database.Add(row);
        await database.SaveChangesAsync(cancellationToken);
        database.Add(new MaintenanceUpdate { RequestId = row.Id, ActorUserId = actor.UserId, ToStatus = "open", CreatedAt = scope.Now });
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(row.Id);
    }
    public async Task<ModuleResult<long>> TransitionAsync(MaintenanceTransitionRequest request, string version, CancellationToken cancellationToken = default)
    {
        var actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var preview = await Visible(actor!).SingleOrDefaultAsync(r => r.Id == request.RequestId, cancellationToken);
        if (preview is null) return ModuleResult<long>.Missing();
        await using var tx = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await scope.LockAsync(preview.TenancyId, null, cancellationToken);
        actor = await scope.ActorAsync(cancellationToken);
        if (!TenancyScope.PartyRole(actor)) return ModuleResult<long>.Failure(TenancyScope.Forbidden);
        var row = await database.Set<MaintenanceRequest>().SingleAsync(r => r.Id == request.RequestId, cancellationToken);
        var check = ModuleRules.Stale(version, row.RowVersion);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var context = await scope.ContextAsync(row.TenancyId, cancellationToken);
        var status = row.Status == "in_progress" ? MaintenanceStatus.InProgress : Enum.Parse<MaintenanceStatus>(row.Status, true);
        check = validation.ValidateTransition(request, new(row.Id, context!, status), actor!);
        if (!check.IsValid) return ModuleResult<long>.Failure(check);
        var next = request.NewStatus == MaintenanceStatus.InProgress ? "in_progress" : "resolved";
        database.Add(new MaintenanceUpdate { RequestId = row.Id, ActorUserId = actor!.UserId, FromStatus = row.Status, ToStatus = next, Note = request.Note, CreatedAt = scope.Now });
        row.Status = next;
        await database.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return ModuleResult<long>.Success(row.Id);
    }
}
