using BashaHishab.Web.Security;

if (args.Length > 0 && args[0] == "initialize-demo-accounts")
{
    Environment.ExitCode = await DemoFixtureCommand.RunAsync(args[1..]);
    return;
}

if (args.Length > 0 && args[0] == "bootstrap-admin")
{
    Environment.ExitCode = await AdminBootstrapCommand.RunAsync(args[1..]);
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFoundation(builder.Configuration);

var app = builder.Build();

// Platform health endpoint for hosting-platform deploys (Render, etc.).
// Registered BEFORE the HTTPS redirection middleware so it is never redirected,
// and it does not touch the database, so it returns 200 immediately.
app.Map("/health", healthApp =>
{
    healthApp.Run(async context =>
    {
        context.Response.StatusCode = 200;
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync("Healthy");
    });
});

app.UseExceptionHandler("/error/500");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Test-host entry point. No automatic migration, bootstrap or business writes at startup.
public partial class Program
{
}
