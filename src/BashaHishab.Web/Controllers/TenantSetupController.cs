using BashaHishab.Application.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[AllowAnonymous, Route("account/tenant-setup")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class TenantSetupController(ITenantOnboardingService service) : Controller
{
    [HttpGet("")]
    public IActionResult Index(string accountId, string token)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("~/Views/Accounts/TenantSetup.cshtml", new TenantSetupRequest(accountId, token, ""));
    }
    [HttpPost("")]
    public async Task<IActionResult> Index(TenantSetupRequest request, CancellationToken cancellationToken)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.CompleteSetupAsync(request, cancellationToken);
        if (result.Succeeded) return Redirect("/account/login");
        ModelState.Clear();
        ModelState.AddModelError("", "The setup link or password could not be accepted. Use a valid link and a password meeting the existing Identity policy.");
        Response.StatusCode = 400;
        return View("~/Views/Accounts/TenantSetup.cshtml", request with { Password = "" });
    }
}
