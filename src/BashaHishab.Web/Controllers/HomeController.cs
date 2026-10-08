using BashaHishab.Application.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace BashaHishab.Web.Controllers;

[AllowAnonymous]
public sealed class HomeController(ILogger<HomeController> logger, IConfiguration configuration) : Controller
{
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        PublicListingPage? listings = null;
        if (!string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
        {
            try
            {
                var result = await HttpContext.RequestServices.GetRequiredService<IPublicListingService>()
                    .BrowseAsync(new PublicListingQuery(PageSize: 6), cancellationToken);
                if (result.Succeeded) listings = result.Data;
            }
            catch (Exception exception) when (exception.GetBaseException() is SqlException or TimeoutException)
            {
                logger.LogWarning("Homepage listing feed unavailable ({ExceptionType}).", exception.GetType().Name);
            }
        }
        return View(listings);
    }
}
