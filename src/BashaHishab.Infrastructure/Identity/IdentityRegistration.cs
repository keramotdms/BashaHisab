using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BashaHishab.Infrastructure.Identity;

public static class IdentityRegistration
{
    public static IServiceCollection AddApplicationIdentity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
            options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
        }).AddIdentityCookies();
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Stores.MaxLengthForKeys = 128;
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
            options.User.RequireUniqueEmail = false; // Optional uniqueness enforced by custom validator + filtered DB index.
            options.SignIn.RequireConfirmedEmail = false;
            options.SignIn.RequireConfirmedPhoneNumber = false;
            options.SignIn.RequireConfirmedAccount = false;
        })
            .AddEntityFrameworkStores<BashaHishabDbContext>()
            .AddSignInManager<ApplicationSignInManager>()
            .AddClaimsPrincipalFactory<ApplicationClaimsPrincipalFactory>()
            .AddUserValidator<ApplicationUserValidator>()
            .AddDefaultTokenProviders();
        // Revalidate the framework stamp on every cookie request, so security changes
        // cannot leave a stale role or disabled account usable during an interval.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "BashaHishab.Identity";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.LoginPath = "/account/login";
            options.AccessDeniedPath = "/account/access-denied";
            options.EventsType = typeof(AccountCookieEvents);
        });
        services.AddScoped<AccountCookieEvents>();
        services.AddScoped<IAuthenticatedUserContext, AuthenticatedUserContext>();
        services.AddScoped<IAccountAuthenticationService, AccountAuthenticationService>();
        services.AddScoped<IAccountAdministrationService, AccountAdministrationService>();
        services.AddScoped<IAdminBootstrapService, AdminBootstrapService>();
        services.TryAddScoped<ITenantInvitationDelivery, PendingTenantInvitationDelivery>();
        services.AddScoped<ITenantOnboardingService, TenantOnboardingService>();
        services.AddScoped<IRoleChangeService, RoleChangeService>();
        return services;
    }
}
