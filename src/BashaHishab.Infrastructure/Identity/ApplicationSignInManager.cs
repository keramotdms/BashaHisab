using BashaHishab.Application.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BashaHishab.Infrastructure.Identity;

public sealed class ApplicationSignInManager(
    UserManager<ApplicationUser> manager, IHttpContextAccessor accessor,
    IUserClaimsPrincipalFactory<ApplicationUser> factory, IOptions<IdentityOptions> options,
    ILogger<SignInManager<ApplicationUser>> logger, IAuthenticationSchemeProvider schemes,
    IUserConfirmation<ApplicationUser> confirmation)
    : SignInManager<ApplicationUser>(manager, accessor, factory, options, logger, schemes, confirmation)
{
    public override Task<bool> CanSignInAsync(ApplicationUser user)
    {
        // PendingApproval deliberately permits login, independently of protected actions.
        if (!user.IsEnabled || AccountIdentityRules.MapActor(user.Id, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled) is null)
            return Task.FromResult(false);
        return base.CanSignInAsync(user);
    }
}
