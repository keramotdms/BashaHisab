using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class SystemOverviewService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser) : ISystemOverviewService
{
    private IQueryable<AccountCounts> AccountsQuery()
    {
        var admin = AccountIdentityRules.RoleValue(AccountRole.Admin);
        var landlord = AccountIdentityRules.RoleValue(AccountRole.Landlord);
        var tenant = AccountIdentityRules.RoleValue(AccountRole.Tenant);
        return database.Users.AsNoTracking().GroupBy(u => 1).Select(g => new AccountCounts
        {
            Total = g.LongCount(),
            Admin = g.LongCount(u => u.PrimaryRole == admin),
            Landlord = g.LongCount(u => u.PrimaryRole == landlord),
            Tenant = g.LongCount(u => u.PrimaryRole == tenant),
            PendingApproval = g.LongCount(u => u.ApprovalStatus == nameof(AccountApproval.PendingApproval)),
            Approved = g.LongCount(u => u.ApprovalStatus == nameof(AccountApproval.Approved)),
            Enabled = g.LongCount(u => u.IsEnabled),
            Disabled = g.LongCount(u => !u.IsEnabled)
        });
    }
    private IQueryable<ListingCounts> ListingsQuery() => database.Set<RentalListing>().AsNoTracking().GroupBy(l => 1).Select(g => new ListingCounts
    {
        Total = g.LongCount(),
        Draft = g.LongCount(l => l.Status == nameof(ListingStatus.Draft)),
        Published = g.LongCount(l => l.Status == nameof(ListingStatus.Published)),
        Paused = g.LongCount(l => l.Status == nameof(ListingStatus.Paused)),
        Closed = g.LongCount(l => l.Status == nameof(ListingStatus.Closed)),
        Hidden = g.LongCount(l => l.Status == nameof(ListingStatus.Hidden))
    });

    public async Task<SystemOverviewResult> GetAsync(CancellationToken cancellationToken = default)
    {
        var access = SystemOverviewRules.Access(await currentUser.GetActorAsync(cancellationToken));
        if (!access.IsValid) return new(SystemOverviewOutcome.Forbidden, null, access);
        // Server-side COUNT_BIG projections: never load individual accounts/listings.
        // Only a successfully empty aggregate query gets zero counts; failures propagate.
        var accounts = await AccountsQuery().SingleOrDefaultAsync(cancellationToken) ?? new AccountCounts();
        var properties = await database.Set<Property>().AsNoTracking().LongCountAsync(cancellationToken);
        var units = await database.Set<Unit>().AsNoTracking().LongCountAsync(cancellationToken);
        var listings = await ListingsQuery().SingleOrDefaultAsync(cancellationToken) ?? new ListingCounts();
        var images = await database.Set<ListingImage>().AsNoTracking().LongCountAsync(cancellationToken);
        // Independent current reads, not a point-in-time reporting/analytics snapshot.
        return new(SystemOverviewOutcome.Success, new(accounts, properties, units, listings, images), new([]));
    }
}
