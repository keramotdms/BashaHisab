using BashaHishab.Application.Accounts;
using BashaHishab.Domain.Accounts;
using BashaHishab.Web.ViewModels.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Route("account")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AccountController : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login(string? returnUrl = null) => View("~/Views/Accounts/Login.cshtml", new LoginForm { ReturnUrl = returnUrl });

    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login(LoginForm form, [FromServices] IAccountAuthenticationService authentication, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View("~/Views/Accounts/Login.cshtml", form);
        var result = await authentication.LoginAsync(new(form.Identifier, form.Password), cancellationToken);
        if (result.Succeeded) return LocalRedirect(Url.IsLocalUrl(form.ReturnUrl) ? form.ReturnUrl! : "/dashboard");
        AddErrors(result);
        form.Password = string.Empty;
        ModelState.Remove(nameof(form.Password));
        return View("~/Views/Accounts/Login.cshtml", form);
    }

    [AllowAnonymous, HttpGet("register/{role}")]
    public IActionResult Register(string role)
    {
        if (!SelfRegistrationRole(role, out _)) return NotFound();
        ViewData["RegistrationRole"] = role;
        return View("~/Views/Accounts/Register.cshtml", new RegistrationForm());
    }

    [AllowAnonymous, HttpPost("register/{role}")]
    public async Task<IActionResult> Register(string role, RegistrationForm form, [FromServices] IAccountAuthenticationService authentication, CancellationToken cancellationToken)
    {
        if (!SelfRegistrationRole(role, out var selectedRole)) return NotFound();
        ViewData["RegistrationRole"] = role;
        if (!ModelState.IsValid) return View("~/Views/Accounts/Register.cshtml", form);
        var result = await authentication.RegisterAsync(new(form.FullName, form.PhoneNumber, form.Email, form.Password), selectedRole, cancellationToken);
        if (result.Succeeded) return RedirectToAction(nameof(Status));
        AddErrors(result);
        form.Password = form.ConfirmPassword = string.Empty;
        ModelState.Remove(nameof(form.Password));
        ModelState.Remove(nameof(form.ConfirmPassword));
        return View("~/Views/Accounts/Register.cshtml", form);
    }

    [AllowAnonymous, HttpPost("logout")]
    public async Task<IActionResult> Logout([FromServices] IAccountAuthenticationService authentication)
    {
        await authentication.LogoutAsync();
        return Redirect("/");
    }

    [Authorize(Policy = AccountPermissions.SignedIn), HttpGet("status")]
    public async Task<IActionResult> Status([FromServices] IAuthenticatedUserContext currentUser, CancellationToken cancellationToken)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        return actor is null ? Challenge() : View("~/Views/Accounts/Status.cshtml", actor);
    }

    [Authorize(Policy = AccountPermissions.SignedIn), HttpGet("change-password")]
    public IActionResult ChangePassword() => View("~/Views/Accounts/ChangePassword.cshtml", new PasswordChangeForm());

    [Authorize(Policy = AccountPermissions.SignedIn), HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(PasswordChangeForm form, [FromServices] IAccountAuthenticationService authentication, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View("~/Views/Accounts/ChangePassword.cshtml", form);
        var result = await authentication.ChangePasswordAsync(new(form.CurrentPassword, form.NewPassword), cancellationToken);
        if (result.Succeeded) return RedirectToAction(nameof(Status));
        AddErrors(result);
        ModelState.Remove(nameof(form.CurrentPassword));
        ModelState.Remove(nameof(form.NewPassword));
        ModelState.Remove(nameof(form.ConfirmPassword));
        return View("~/Views/Accounts/ChangePassword.cshtml", new PasswordChangeForm());
    }

    [AllowAnonymous, HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Accounts/AccessDenied.cshtml");
    }

    private void AddErrors(AuthenticationResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
    }

    private static bool SelfRegistrationRole(string value, out AccountRole role) =>
        AccountIdentityRules.TryRole(value, out role) && role is AccountRole.Landlord or AccountRole.Tenant;
}
