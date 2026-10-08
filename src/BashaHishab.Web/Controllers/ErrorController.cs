using BashaHishab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace BashaHishab.Web.Controllers;

[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ErrorController : Controller
{
    [Route("/error/{statusCode:int?}")]
    public IActionResult Index(int statusCode = StatusCodes.Status500InternalServerError)
    {
        if (statusCode is < 400 or > 599)
        {
            statusCode = StatusCodes.Status500InternalServerError;
        }

        var title = ReasonPhrases.GetReasonPhrase(statusCode);
        var message = statusCode >= 500
            ? "An unexpected error occurred. Please try again later."
            : "The request could not be completed.";
        var acceptsJson = Request.GetTypedHeaders().Accept?.Any(value =>
            value.Quality != 0 && (value.MediaType.Value is "application/json" or "application/problem+json")) == true;

        if (acceptsJson)
        {
            return Problem(statusCode: statusCode, title: title, detail: message);
        }

        Response.StatusCode = statusCode;
        return View("~/Views/Shared/Error.cshtml", new ErrorViewModel(statusCode, title, message, HttpContext.TraceIdentifier));
    }
}
