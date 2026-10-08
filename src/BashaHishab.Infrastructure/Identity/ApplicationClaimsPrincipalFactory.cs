using System.Security.Claims;
using BashaHishab.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BashaHishab.Infrastructure.Identity;

public sealed class ApplicationClaimsPrincipalFactory(UserManager<ApplicationUser> manager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser>(manager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        // AspNetUserClaims cannot become a second role/approval source.
        MapPrimaryRole(identity, user.PrimaryRole, Options.ClaimsIdentity.RoleClaimType);
        return identity;
    }

    public static void MapPrimaryRole(ClaimsIdentity identity, string primaryRole, string roleClaimType)
    {
        foreach (var claim in identity.FindAll(roleClaimType).ToArray()) identity.RemoveClaim(claim);
        if (AccountIdentityRules.TryRole(primaryRole, out _)) identity.AddClaim(new Claim(roleClaimType, primaryRole));
    }
}
