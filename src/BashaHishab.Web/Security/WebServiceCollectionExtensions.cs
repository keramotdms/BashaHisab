using System.Security.Claims;
using System.Threading.RateLimiting;
using BashaHishab.Infrastructure;
using BashaHishab.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BashaHishab.Web.Security;

public static class WebServiceCollectionExtensions
{
    public static IServiceCollection AddFoundation(this IServiceCollection services, IConfiguration configuration)
    {
        // Setup links and posted credentials must not appear in framework URL/model-binding diagnostics.
        services.AddLogging(logging =>
        {
            logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
            logging.AddFilter("Microsoft.AspNetCore.Mvc.ModelBinding", LogLevel.Warning);
        });
        services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        services.AddRazorComponents();
        services.AddApplicationIdentity();
        services.AddAccountAuthorization();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        services.AddInfrastructure(configuration);
        services.AddApplicationValidation();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("InquiryWrites", context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Clamp(configuration.GetValue("Security:InquiryWritesPerMinute", 60), 1, 1000),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        });

        return services;
    }
}
