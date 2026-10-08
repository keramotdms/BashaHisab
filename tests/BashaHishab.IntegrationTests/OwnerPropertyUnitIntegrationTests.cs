using System.Globalization;
using System.Net;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Infrastructure.Persistence;
using BashaHishab.Web.Controllers;
using BashaHishab.Web.Security;
using BashaHishab.Web.ViewModels.PropertyUnits;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class OwnerPropertyUnitIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public OwnerPropertyUnitIntegrationTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/owner/properties")]
    [InlineData("/owner/properties/create")]
    [InlineData("/owner/properties/7/units")]
    [InlineData("/owner/properties/7/units/create")]
    public async Task OwnerPagesChallengeAnonymousBeforeResolvingPersistence(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("/owner/properties/create")]
    [InlineData("/owner/properties/7/units/create")]
    public async Task CreationCommandsChallengeAnonymousBeforeResolvingPersistence(string path)
    {
        using var client = _factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var response = await client.PostAsync(path, new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://localhost/account/login", response.Headers.Location?.ToString());
    }

    [Fact]
    public void ServiceUsesRealEfRegistrationWithoutOpeningConnection()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:DefaultConnection"] = "Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True" }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFoundation(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.IsType<PropertyUnitService>(scope.ServiceProvider.GetRequiredService<IPropertyUnitService>());
    }

    [Fact]
    public void RoutesRequireLandlordAndWritesRetainAntiforgery()
    {
        var controller = typeof(OwnerPropertiesController);
        var authorization = Assert.Single(controller.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(AccountPermissions.Landlord, authorization.Policy);
        Assert.Empty(controller.GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
        var actions = controller.GetMethods().Where(x => x.DeclaringType == controller).ToArray();
        Assert.DoesNotContain(actions, x => x.Name is "Edit" or "Delete" or "Transfer" or "Publish");
        var writes = actions.Where(x => x.GetCustomAttributes(typeof(HttpPostAttribute), true).Length != 0).ToArray();
        Assert.Equal(2, writes.Length);
        Assert.All(writes, x => Assert.Empty(x.GetCustomAttributes(typeof(IgnoreAntiforgeryTokenAttribute), true)));
        using var scope = _factory.Services.CreateScope();
        var mvc = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<MvcOptions>>().Value;
        Assert.Contains(mvc.Filters, x => x is AutoValidateAntiforgeryTokenAttribute);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" Custom type ")]
    public async Task RealMvcBindingPreservesPropertyTypeIncludingBlanks(string input)
    {
        var binding = await BindUnitForm(new Dictionary<string, string> { ["Form.PropertyType"] = input });
        Assert.True(binding.Result.IsModelSet);
        var form = Assert.IsType<OwnerUnitForm>(binding.Result.Model);
        Assert.Equal(input, form.PropertyType);
    }

    [Theory]
    [InlineData("Form.Bedrooms", "1.5")]
    [InlineData("Form.Bathrooms", "2.5")]
    [InlineData("Form.Size", "1.5")]
    [InlineData("Form.Size", "2147483648")]
    public async Task RealMvcBindingRejectsFractionalOrOverflowingIntegerFields(string field, string input)
    {
        var binding = await BindUnitForm(new Dictionary<string, string> { [field] = input });
        Assert.False(binding.ModelState.IsValid);
        Assert.NotEmpty(binding.ModelState[field]!.Errors);
    }

    private async Task<ModelBindingContext> BindUnitForm(Dictionary<string, string> values)
    {
        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var metadata = services.GetRequiredService<IModelMetadataProvider>().GetMetadataForType(typeof(OwnerUnitForm));
        var binder = services.GetRequiredService<IModelBinderFactory>().CreateBinder(new() { Metadata = metadata });
        var query = new QueryCollection(values.ToDictionary(x => x.Key, x => new Microsoft.Extensions.Primitives.StringValues(x.Value)));
        var http = new DefaultHttpContext { RequestServices = services };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor(), new ModelStateDictionary());
        var binding = DefaultModelBindingContext.CreateBindingContext(action, new QueryStringValueProvider(BindingSource.Query, query, CultureInfo.InvariantCulture),
            metadata, null, "Form");
        await binder.BindModelAsync(binding);
        return binding;
    }
}
