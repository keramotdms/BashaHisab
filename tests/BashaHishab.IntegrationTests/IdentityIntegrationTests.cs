using System.Net;
using System.Security.Claims;
using BashaHishab.Application.Accounts;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BashaHishab.IntegrationTests;

public sealed class IdentityIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public IdentityIntegrationTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/account/login", "Sign in")]
    [InlineData("/account/register/tenant", "Register as tenant")]
    [InlineData("/account/register/landlord", "Register as landlord")]
    public async Task AnonymousAccountFormsRenderWithoutSql(string path, string content)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains(content, html);
        Assert.Contains("__RequestVerificationToken", html);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task AdminSelfRegistrationAndGetLogoutAreNotExposed()
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/account/register/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync("/account/logout")).StatusCode);
    }

    [Theory]
    [InlineData("/account/login")]
    [InlineData("/account/register/tenant")]
    [InlineData("/account/logout")]
    [InlineData("/account/change-password")]
    public async Task AuthenticationWritesRequireAntiforgery(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.PostAsync(path, new FormUrlEncodedContent([]));
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Redirect });
        if (path != "/account/change-password") Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/account/status")]
    [InlineData("/account/change-password")]
    public async Task ProtectedAccountScreensChallengeWithoutOpeningSql(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task IdentityStoresAndSecurityOptionsResolveWithoutConnecting()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var scoped = scope.ServiceProvider;
        var manager = scoped.GetRequiredService<UserManager<ApplicationUser>>();
        var signIn = scoped.GetRequiredService<SignInManager<ApplicationUser>>();
        Assert.IsType<ApplicationSignInManager>(signIn);
        Assert.IsType<ApplicationClaimsPrincipalFactory>(scoped.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>());
        Assert.NotNull(scoped.GetRequiredService<IAccountAuthenticationService>());
        Assert.Null(await scoped.GetRequiredService<IAuthenticatedUserContext>().GetActorAsync());
        var cookie = scoped.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(IdentityConstants.ApplicationScheme);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, cookie.Cookie.SameSite);
        Assert.Equal(typeof(AccountCookieEvents), cookie.EventsType);
        Assert.Equal(TimeSpan.Zero, scoped.GetRequiredService<IOptions<SecurityStampValidatorOptions>>().Value.ValidationInterval);
        Assert.False(manager.Options.User.RequireUniqueEmail);
        Assert.False(manager.Options.SignIn.RequireConfirmedPhoneNumber);
        Assert.True(manager.Options.Lockout.AllowedForNewUsers);
        Assert.Equal(128, manager.Options.Stores.MaxLengthForKeys);
        Assert.False(manager.SupportsUserRole);
        Assert.True(manager.SupportsUserSecurityStamp);
        Assert.Contains(manager.UserValidators, validator => validator is ApplicationUserValidator);
        var user = new ApplicationUser { PrimaryRole = "tenant", ApprovalStatus = "PendingApproval", IsEnabled = true };
        Assert.True(await signIn.CanSignInAsync(user));
        user.IsEnabled = false;
        Assert.False(await signIn.CanSignInAsync(user));
        user.IsEnabled = true;
        user.PrimaryRole = "owner";
        Assert.False(await signIn.CanSignInAsync(user));
        var passwordValidator = Assert.Single(manager.PasswordValidators);
        Assert.False((await passwordValidator.ValidateAsync(manager, user, "weak")).Succeeded);
        Assert.True((await passwordValidator.ValidateAsync(manager, user, "Test-only password 123!")).Succeeded);

        // Sign-out writes real framework cookie expiration; no database query is involved.
        var http = new DefaultHttpContext { RequestServices = scoped };
        http.Request.Scheme = "https";
        scoped.GetRequiredService<IHttpContextAccessor>().HttpContext = http;
        await scoped.GetRequiredService<IAccountAuthenticationService>().LogoutAsync();
        var cookies = http.Response.Headers.SetCookie.ToString();
        Assert.Contains("BashaHishab.Identity=", cookies);
        Assert.Contains("expires=", cookies);
        Assert.Contains("secure", cookies);
        Assert.Contains("httponly", cookies);
    }

    [Fact]
    public void ClaimsUseOnlyPrimaryRoleAndRemoveStoredRoleEscalations()
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, "admin"), new Claim(ClaimTypes.Role, "owner")], "Identity");
        ApplicationClaimsPrincipalFactory.MapPrimaryRole(identity, "tenant", ClaimTypes.Role);
        var role = Assert.Single(identity.FindAll(ClaimTypes.Role));
        Assert.Equal("tenant", role.Value);
        ApplicationClaimsPrincipalFactory.MapPrimaryRole(identity, "unknown", ClaimTypes.Role);
        Assert.Empty(identity.FindAll(ClaimTypes.Role));
    }

    [Fact]
    public void FrameworkHashesPasswordsAndRejectsIncorrectCredentials()
    {
        var user = new ApplicationUser();
        var hasher = new PasswordHasher<ApplicationUser>();
        var hash = hasher.HashPassword(user, "Test-only password 123!");
        Assert.NotEqual("Test-only password 123!", hash);
        Assert.NotEqual(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, hash, "Test-only password 123!"));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, hash, "wrong"));
        Assert.NotEqual(hash, hasher.HashPassword(user, "Test-only password 123!"));
    }

    [Fact]
    public async Task DefaultAuthorizeRequiresBusinessApprovalButSignedInPolicyIsSeparate()
    {
        var options = _factory.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        Assert.Contains(options.DefaultPolicy.Requirements, requirement => requirement is AccountPermissionRequirement { Permission: AccountPermissions.Business });
        Assert.Contains(options.GetPolicy(AccountPermissions.SignedIn)!.Requirements,
            requirement => requirement is AccountPermissionRequirement { Permission: AccountPermissions.SignedIn });
        var schemes = _factory.Services.GetRequiredService<IAuthenticationSchemeProvider>();
        Assert.Equal(IdentityConstants.ApplicationScheme, (await schemes.GetDefaultAuthenticateSchemeAsync())?.Name);
    }
}
