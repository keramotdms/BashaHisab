using BashaHishab.Application.Accounts;
using Microsoft.AspNetCore.Authorization;

namespace BashaHishab.Web.Security;

public sealed record AccountPermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed class AccountPermissionHandler(IAuthenticatedUserContext currentUser) : AuthorizationHandler<AccountPermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AccountPermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;
        if (AccountPermissions.Allows(await currentUser.GetActorAsync(), requirement.Permission)) context.Succeed(requirement);
    }
}

public static class AccountAuthorization
{
    public static IServiceCollection AddAccountAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, AccountPermissionHandler>();
        services.AddAuthorization(options =>
        {
            string[] permissions = [AccountPermissions.SignedIn, AccountPermissions.Business, AccountPermissions.Landlord,
                AccountPermissions.Tenant, AccountPermissions.AccountAdministration, AccountPermissions.ListingModeration,
                AccountPermissions.SystemCounts, AccountPermissions.PaymentReview];
            foreach (var permission in permissions)
                options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().AddRequirements(new AccountPermissionRequirement(permission)));
            options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser()
                .AddRequirements(new AccountPermissionRequirement(AccountPermissions.Business)).Build();
        });
        return services;
    }
}
