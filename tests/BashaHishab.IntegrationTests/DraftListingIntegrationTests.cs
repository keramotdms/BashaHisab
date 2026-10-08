using System.Globalization;
using System.Net;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using BashaHishab.Web.Controllers;
using BashaHishab.Web.Security;
using BashaHishab.Web.ViewModels.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace BashaHishab.IntegrationTests;

public sealed class DraftLookupSqlFactAttribute : FactAttribute
{
    public DraftLookupSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASHAHISHAB_DRAFT_LOOKUP_VERIFICATION_CONNECTION")))
            Skip = "Configure a migrated development SQL database containing an existing approved landlord and owned unit for read-only lookup verification.";
    }
}

public sealed class DraftListingIntegrationTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/owner/listings/drafts")]
    [InlineData("/owner/listings/drafts/7")]
    [InlineData("/owner/listings/drafts/create/7")]
    [InlineData("/owner/listings/drafts/7/edit")]
    public async Task PrivateScreensChallengeAnonymousWithoutSql(string path)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("/owner/listings/drafts/create/7")]
    [InlineData("/owner/listings/drafts/7/edit")]
    public async Task SaveCommandsChallengeAnonymousWithoutSql(string path)
    {
        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.PostAsync(path, new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public void RealServiceAndOwnerQueriesCompileToSqlWithoutExecutingConnection()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var service = Assert.IsType<DraftListingService>(scope.ServiceProvider.GetRequiredService<IDraftListingService>());
        // Inspect the actual adapter's query translation, not a substitute store or a successful write.
        foreach (var name in new[] { "OwnedListings", "UnitDetails" })
        {
            var method = typeof(DraftListingService).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            var query = Assert.IsAssignableFrom<IQueryable>(method.Invoke(service,
                name == "UnitDetails" ? ["owner-probe", null] : ["owner-probe"]));
            var sql = query.ToQueryString();
            Assert.Contains("LandlordId", sql);
            Assert.Contains("owner-probe", sql);
            Assert.Contains("WHERE", sql);
        }
    }

    [Fact]
    public void CreateDraftUnitLookupTranslatesItsTargetFilterToSql()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDraftListingService>();
        var method = typeof(DraftListingService).GetMethod("UnitDetails", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var query = Assert.IsAssignableFrom<IQueryable<DraftUnit>>(method.Invoke(service, ["owner-probe", 4L]));
        var sql = query.ToQueryString();
        Assert.Contains("LandlordId", sql);
        Assert.Contains("unitId", sql);
        Assert.Contains("WHERE", sql);
    }

    [DraftLookupSqlFact]
    public async Task ExistingOwnedUnitLoadsThroughRealAuthenticatedDraftServiceWithoutWrites()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = Environment.GetEnvironmentVariable("BASHAHISHAB_DRAFT_LOOKUP_VERIFICATION_CONNECTION") }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BashaHishabDbContext>();
        var owned = await (from unit in database.Set<Unit>().AsNoTracking()
                           join property in database.Set<Property>() on unit.PropertyId equals property.Id
                           join user in database.Users on property.LandlordId equals user.Id
                           where user.PrimaryRole == "landlord" && user.ApprovalStatus == "Approved" && user.IsEnabled
                           orderby unit.Id
                           select new { UnitId = unit.Id, OwnerId = user.Id }).FirstAsync();
        var owner = await database.Users.SingleAsync(user => user.Id == owned.OwnerId);
        var principal = await scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>().CreateAsync(owner);
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider, User = principal };
        try
        {
            var result = await scope.ServiceProvider.GetRequiredService<IDraftListingService>().GetUnitAsync(owned.UnitId);
            Assert.True(result.Succeeded);
            Assert.Equal(owned.UnitId, result.Data!.UnitId);
            Assert.DoesNotContain(database.ChangeTracker.Entries(), entry =>
                entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }

    [Fact]
    public void RoutesHaveOwnerPolicyAndAntiforgeryWithoutPublicationOrDelete()
    {
        var type = typeof(OwnerDraftListingsController);
        Assert.Equal(AccountPermissions.Landlord, Assert.Single(type.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>()).Policy);
        Assert.Empty(type.GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
        var methods = type.GetMethods().Where(m => m.DeclaringType == type).ToArray();
        Assert.DoesNotContain(methods, m => m.Name is "Publish" or "Delete" or "Pause" or "Close");
        var commands = methods.Where(m => m.GetCustomAttributes(typeof(HttpPostAttribute), true).Length != 0).ToArray();
        Assert.Equal(2, commands.Length);
        Assert.All(commands, m => Assert.Empty(m.GetCustomAttributes(typeof(IgnoreAntiforgeryTokenAttribute), true)));
        using var scope = factory.Services.CreateScope();
        Assert.Contains(scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value.Filters,
            f => f is AutoValidateAntiforgeryTokenAttribute);
    }

    [Fact]
    public async Task RealBinderReadsRepeatedAudiencesAndDateWhileIgnoringOwnerAndState()
    {
        var binding = await Bind(new()
        {
            ["Form.Title"] = "Example",
            ["Form.Description"] = "<script>text</script>",
            ["Form.AdvertisedRent"] = "18000.25",
            ["Form.Availability"] = "NotAvailable",
            ["Form.AvailableFrom"] = "2026-10-10",
            ["Form.Audiences"] = new StringValues(["Bachelor", "SmallFamily"]),
            ["Form.OwnerId"] = "another",
            ["Form.Status"] = "Published",
            ["Form.UnitId"] = "9"
        });
        Assert.True(binding.ModelState.IsValid, string.Join("; ", binding.ModelState.SelectMany(pair => pair.Value!.Errors.Select(error => $"{pair.Key}: {error.ErrorMessage} {error.Exception?.Message}"))));
        var form = Assert.IsType<DraftListingForm>(binding.Result.Model);
        Assert.Equal(new[] { ListingAudienceType.Bachelor, ListingAudienceType.SmallFamily }, form.Audiences);
        Assert.Equal(new DateOnly(2026, 10, 10), form.AvailableFrom);
        Assert.Equal(ListingAvailability.NotAvailable, form.Availability);
        Assert.Equal(18000.25m, form.AdvertisedRent);
        Assert.Equal(7, form.Creation(7).UnitId);
        Assert.Equal("<script>text</script>", form.Description); // Razor encodes this; no HTML rendering contract.
    }

    [Theory]
    [InlineData("Form.Availability", "unapproved")]
    [InlineData("Form.Audiences", "unapproved")]
    [InlineData("Form.AvailableFrom", "not-a-date")]
    [InlineData("Form.AdvertisedRent", "not-a-number")]
    public async Task MalformedFormValuesFailRealBinding(string field, string value)
    {
        var binding = await Bind(new() { [field] = value });
        Assert.False(binding.ModelState.IsValid);
        Assert.NotEmpty(binding.ModelState[field]!.Errors);
    }

    [Fact]
    public async Task BlankDateRemainsAbsentAndDefaultAvailabilityIsAvailable()
    {
        var binding = await Bind(new() { ["Form.AvailableFrom"] = "" });
        var form = Assert.IsType<DraftListingForm>(binding.Result.Model);
        Assert.Null(form.AvailableFrom);
        Assert.Equal(ListingAvailability.Available, form.Availability);
        Assert.Empty(form.Audiences);
    }

    private async Task<ModelBindingContext> Bind(Dictionary<string, StringValues> values)
    {
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var metadata = services.GetRequiredService<IModelMetadataProvider>().GetMetadataForType(typeof(DraftListingForm));
        var binder = services.GetRequiredService<IModelBinderFactory>().CreateBinder(new() { Metadata = metadata });
        var http = new DefaultHttpContext { RequestServices = services };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary());
        var binding = DefaultModelBindingContext.CreateBindingContext(action,
            new QueryStringValueProvider(BindingSource.Query, new QueryCollection(values), CultureInfo.InvariantCulture), metadata, null, "Form");
        await binder.BindModelAsync(binding);
        if (binding.Result.IsModelSet)
            services.GetRequiredService<Microsoft.AspNetCore.Mvc.ModelBinding.Validation.IObjectModelValidator>()
                .Validate(action, binding.ValidationState, "Form", binding.Result.Model);
        return binding;
    }
}
