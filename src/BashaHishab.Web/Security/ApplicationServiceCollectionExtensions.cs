using BashaHishab.Application.Administration;
using BashaHishab.Application.Advances;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Maintenance;
using BashaHishab.Application.Marketplace;
using BashaHishab.Application.Payments;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Application.Tenancies;

namespace BashaHishab.Web.Security;

// Web is the approved composition root; core projects need no DI/framework packages.
public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationValidation(this IServiceCollection services)
    {
        services.AddScoped<IPropertyUnitValidationService, PropertyUnitValidationService>();
        services.AddScoped<IListingValidationService, ListingValidationService>();
        services.AddScoped<IImageValidationService, ImageValidationService>();
        services.AddScoped<IBillingValidationService, BillingValidationService>();
        services.AddScoped<IPaymentValidationService, PaymentValidationService>();
        services.AddScoped<ILedgerValidationService, LedgerValidationService>();
        services.AddScoped<IMaintenanceValidationService, MaintenanceValidationService>();
        services.AddScoped<ITenancyValidationService, TenancyValidationService>();
        services.AddScoped<IAccountAdministrationValidationService, AccountAdministrationValidationService>();
        return services;
    }
}
