using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.Infrastructure.Identity;

public sealed class AuthenticatedUserContext(IHttpContextAccessor accessor, IServiceProvider services)
    : IAuthenticatedUserContext
{
    public async Task<BusinessActor?> GetActorAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) return null;
        // Resolve persistence only for an authenticated request; anonymous shell stays database-free.
        var signInManager = services.GetRequiredService<SignInManager<ApplicationUser>>();
        // Do not trust browser claims for current role, approval or enabled state.
        var user = await signInManager.ValidateSecurityStampAsync(principal);
        if (user is null || !await signInManager.CanSignInAsync(user)) return null;
        return AccountIdentityRules.MapActor(user.Id, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled);
    }
}
