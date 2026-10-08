using BashaHishab.Application.Administration;
using BashaHishab.Application.Advances;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Maintenance;
using BashaHishab.Application.Marketplace;
using BashaHishab.Application.Payments;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Application.Tenancies;
using BashaHishab.Web.Security;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.IntegrationTests;

public sealed class ApplicationRegistrationTests
{
    [Fact]
    public void ValidationServicesResolveWithoutDatabaseOrAuthenticationRegistrations()
    {
        var services = new ServiceCollection().AddApplicationValidation();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();
        Type[] contracts =
        [
            typeof(IPropertyUnitValidationService), typeof(IListingValidationService), typeof(IImageValidationService),
            typeof(IBillingValidationService), typeof(IPaymentValidationService), typeof(ILedgerValidationService),
            typeof(IMaintenanceValidationService), typeof(ITenancyValidationService), typeof(IAccountAdministrationValidationService)
        ];
        Assert.All(contracts, contract => Assert.NotNull(scope.ServiceProvider.GetRequiredService(contract)));
        Assert.All(services, registration => Assert.Equal(ServiceLifetime.Scoped, registration.Lifetime));
    }
}
