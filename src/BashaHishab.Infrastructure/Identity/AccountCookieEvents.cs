using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.Infrastructure.Identity;

public sealed class AccountCookieEvents(IServiceProvider services) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal is null) return;
        var manager = services.GetRequiredService<SignInManager<ApplicationUser>>();
        var user = await manager.ValidateSecurityStampAsync(context.Principal);
        if (user is not null && await manager.CanSignInAsync(user)) return;
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }
}
