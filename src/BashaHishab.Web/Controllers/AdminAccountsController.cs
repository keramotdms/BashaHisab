using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using BashaHishab.Web.ViewModels.Administration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Route("admin/accounts")]
[Authorize(Policy = AccountPermissions.AccountAdministration)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminAccountsController : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AccountListRequest query, [FromServices] IAccountAdministrationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListAsync(query, cancellationToken);
        return result.Succeeded ? View("~/Views/Administration/Accounts.cshtml", result.Data) : Failure(result.Outcome);
    }

    [HttpGet("{id}")]
    public Task<IActionResult> Details([FromRoute] string id, [FromServices] IAccountAdministrationService service, CancellationToken cancellationToken) =>
        DetailView(id, service, cancellationToken);

    [HttpGet("{id}/history")]
    public async Task<IActionResult> History([FromRoute] string id, [FromQuery] int? page, [FromQuery] int? pageSize,
        [FromServices] IAccountAdministrationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.HistoryAsync(new(id, page ?? 1, pageSize ?? 25), cancellationToken);
        return result.Succeeded ? View("~/Views/Administration/AccountHistory.cshtml", result.Data) : Failure(result.Outcome);
    }

    [HttpPost("{id}/approve")]
    public async Task<IActionResult> Approve([FromRoute] string id, AccountApprovalForm form,
        [FromServices] IAccountAdministrationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { Response.StatusCode = 400; return await DetailView(id, service, cancellationToken); }
        var result = await service.ApproveAsync(new(id, form.ExpectedConcurrencyStamp), cancellationToken);
        return await CommandResult(id, result, service, cancellationToken);
    }

    [HttpPost("{id}/enable")]
    public async Task<IActionResult> Enable([FromRoute] string id, AccountEnabledForm form,
        [FromServices] IAccountAdministrationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { Response.StatusCode = 400; return await DetailView(id, service, cancellationToken, form); }
        var result = await service.EnableAsync(new(id, form.ExpectedConcurrencyStamp, form.Reason), cancellationToken);
        return await CommandResult(id, result, service, cancellationToken, form);
    }

    [HttpPost("{id}/disable")]
    public async Task<IActionResult> Disable([FromRoute] string id, AccountEnabledForm form,
        [FromServices] IAccountAdministrationService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { Response.StatusCode = 400; return await DetailView(id, service, cancellationToken, form); }
        var result = await service.DisableAsync(new(id, form.ExpectedConcurrencyStamp, form.Reason), cancellationToken);
        return await CommandResult(id, result, service, cancellationToken, form);
    }

    private async Task<IActionResult> CommandResult(string id, AdministrationResult<AccountCommandReceipt> result,
        IAccountAdministrationService service, CancellationToken cancellationToken, AccountEnabledForm? form = null)
    {
        if (result.Succeeded)
        {
            if (result.Data!.CurrentSessionInvalidated)
            {
                await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                return Redirect("/account/login");
            }
            return RedirectToAction(nameof(Details), new { id });
        }
        if (result.Outcome is AdministrationOutcome.Forbidden or AdministrationOutcome.NotFound) return Failure(result.Outcome);
        foreach (var issue in result.Validation.Issues) ModelState.AddModelError(string.Empty, issue.Message);
        Response.StatusCode = result.Outcome == AdministrationOutcome.Conflict ? 409 : 400;
        return await DetailView(id, service, cancellationToken, form);
    }

    private async Task<IActionResult> DetailView(string id, IAccountAdministrationService service,
        CancellationToken cancellationToken, AccountEnabledForm? form = null)
    {
        var account = await service.GetAsync(id, cancellationToken);
        if (!account.Succeeded) return Failure(account.Outcome);
        var history = await service.HistoryAsync(new(id), cancellationToken);
        if (!history.Succeeded) return Failure(history.Outcome);
        return View("~/Views/Administration/AccountDetails.cshtml", new AccountAdministrationDetailViewModel(account.Data!, history.Data!,
            form ?? new() { ExpectedConcurrencyStamp = account.Data!.ConcurrencyStamp ?? string.Empty }));
    }

    private IActionResult Failure(AdministrationOutcome outcome) => outcome switch
    {
        AdministrationOutcome.Forbidden => Forbid(),
        AdministrationOutcome.NotFound => NotFound(),
        AdministrationOutcome.Conflict => StatusCode(409),
        _ => BadRequest()
    };
}
