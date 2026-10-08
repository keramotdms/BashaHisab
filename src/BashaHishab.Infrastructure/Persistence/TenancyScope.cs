using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using BashaHishab.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

// Shared authoritative relationship/balance reads. Writes lock Unit -> Tenancy -> Bill -> Payment.
public sealed class TenancyScope(BashaHishabDbContext database, IAuthenticatedUserContext currentUser, TimeProvider clock)
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(Now, TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka")));
    public async Task<BusinessActor?> ActorAsync(CancellationToken token)
    {
        var actor = await currentUser.GetActorAsync(token);
        if (actor is null) return null;
        if (database.Database.CurrentTransaction is not null)
        {
            // Re-read account/security state instead of accepting a tracked pre-transaction identity.
            await database.Users.FromSqlInterpolated($"SELECT * FROM dbo.AspNetUsers WITH (HOLDLOCK) WHERE Id={actor.UserId}").AsNoTracking().SingleOrDefaultAsync(token);
        }
        var tracked = database.Users.Local.FirstOrDefault(u => u.Id == actor.UserId);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        return await currentUser.GetActorAsync(token);
    }
    public static bool PartyRole(BusinessActor? actor) => actor is { IsEnabled: true, Approval: AccountApproval.Approved, Role: AccountRole.Landlord or AccountRole.Tenant };
    public static ValidationResult Forbidden => ModuleRules.Error("Actor", "forbidden", "An approved, enabled participant account is required.", ValidationIssueKind.Forbidden);
    public IQueryable<Tenancy> Visible(BusinessActor actor) => database.Set<Tenancy>().AsNoTracking().Where(t =>
        (actor.Role == AccountRole.Tenant && t.TenantId == actor.UserId) ||
        (actor.Role == AccountRole.Landlord && database.Set<Unit>().Any(u => u.Id == t.UnitId &&
            database.Set<Property>().Any(p => p.Id == u.PropertyId && p.LandlordId == actor.UserId))));
    public async Task<TenancyContext?> ContextAsync(long id, CancellationToken token)
    {
        var row = await (from t in database.Set<Tenancy>()
                         where t.Id == id
                         join u in database.Set<Unit>() on t.UnitId equals u.Id
                         join p in database.Set<Property>() on u.PropertyId equals p.Id
                         select new { t.Id, t.UnitId, t.TenantId, p.LandlordId, t.Status }).SingleOrDefaultAsync(token);
        return row is null ? null : new(row.Id, row.UnitId, row.TenantId, row.LandlordId, Enum.Parse<TenancyStatus>(row.Status));
    }
    public async Task LockAsync(long tenancyId, long? billId, CancellationToken token)
    {
        await ActorAsync(token);
        var unitId = await database.Set<Tenancy>().Where(t => t.Id == tenancyId).Select(t => t.UnitId).SingleAsync(token);
        await database.Set<Unit>().FromSqlInterpolated($"SELECT * FROM dbo.units WITH (UPDLOCK,HOLDLOCK) WHERE Id={unitId}").SingleAsync(token);
        await database.Set<Tenancy>().FromSqlInterpolated($"SELECT * FROM dbo.tenancies WITH (UPDLOCK,HOLDLOCK) WHERE Id={tenancyId}").SingleAsync(token);
        if (billId is { } bill) await database.Set<Bill>().FromSqlInterpolated($"SELECT * FROM dbo.bills WITH (UPDLOCK,HOLDLOCK) WHERE Id={bill}").SingleOrDefaultAsync(token);
    }
    public async Task<decimal> OutstandingAsync(long billId, CancellationToken token) =>
        (await database.Set<BillItem>().Where(i => i.BillId == billId).SumAsync(i => (decimal?)i.Amount, token) ?? 0m)
        - (await database.Set<PaymentAllocation>().Where(a => a.BillId == billId).SumAsync(a => (decimal?)a.Amount, token) ?? 0m)
        - (await database.Set<PrepaidLedgerEntry>().Where(e => e.BillId == billId && e.EntryType == "applied").SumAsync(e => (decimal?)e.Amount, token) ?? 0m);
    public async Task<decimal> PrepaidAsync(long id, CancellationToken token) => await database.Set<PrepaidLedgerEntry>().Where(e => e.TenancyId == id)
        .SumAsync(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount), token) ?? 0m;
    public async Task<decimal> DepositAsync(long id, CancellationToken token) => await database.Set<DepositLedgerEntry>().Where(e => e.TenancyId == id)
        .SumAsync(e => (decimal?)(e.EntryType == "received" ? e.Amount : -e.Amount), token) ?? 0m;
}
