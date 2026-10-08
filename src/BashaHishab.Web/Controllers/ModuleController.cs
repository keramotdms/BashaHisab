using BashaHishab.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

public abstract class ModuleController : Controller
{
    protected IActionResult Show<T>(ModuleResult<T> result, string view) => result.Succeeded ? View(view, result.Data) : Failure(result);
    protected IActionResult Failure<T>(ModuleResult<T> result)
    {
        if (result.NotFound) return NotFound();
        if (result.Validation.Issues.Any(i => i.Kind == ValidationIssueKind.Forbidden)) return Forbid();
        Response.StatusCode = result.Validation.Issues.Any(i => i.Kind is ValidationIssueKind.BusinessRule or ValidationIssueKind.DecisionRequired) ? 409 : 400;
        return View("~/Views/Shared/ModuleError.cshtml", result.Validation);
    }
    protected IActionResult InvalidForm() => Failure(ModuleResult<long>.Failure(ModuleRules.Error("Form", "input", "The submitted fields are invalid. Return to the form and check the values.")));
}
