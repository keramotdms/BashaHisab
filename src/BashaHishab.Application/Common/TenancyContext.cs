using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Tenancies;

namespace BashaHishab.Application.Common;

// Loaded by a future authorized persistence adapter; not a request DTO.
public sealed record TenancyContext(long TenancyId, long UnitId, string TenantId, string LandlordId, TenancyStatus Status);

internal static class TenancyAccess
{
    internal static void Landlord(Rules rules, TenancyContext context, BusinessActor actor)
    {
        rules.Actor(actor, AccountRole.Landlord);
        rules.Member(actor.UserId == context.LandlordId);
    }

    internal static void Party(Rules rules, TenancyContext context, BusinessActor actor)
    {
        rules.Actor(actor, AccountRole.Landlord, AccountRole.Tenant);
        rules.Member((actor.Role == AccountRole.Landlord && actor.UserId == context.LandlordId)
            || (actor.Role == AccountRole.Tenant && actor.UserId == context.TenantId));
    }
}
