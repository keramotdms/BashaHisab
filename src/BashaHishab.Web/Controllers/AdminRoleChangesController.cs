using BashaHishab.Application.Accounts;
using BashaHishab.Application.Administration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.AccountAdministration), Route("admin/accounts")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminRoleChangesController(IRoleChangeService service) : ModuleController
{
    [HttpPost("{id}/role-change")]
    public async Task<IActionResult> Change(string id, RoleChangeRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || id != request.AccountId) return InvalidForm();
        var result = await service.ChangeAsync(request, cancellationToken);
        return result.Succeeded ? Redirect("/admin/accounts/" + Uri.EscapeDataString(id)) : Failure(result);
    }
}
