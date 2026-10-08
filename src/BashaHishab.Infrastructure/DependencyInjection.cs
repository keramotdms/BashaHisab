using BashaHishab.Application.Administration;
using BashaHishab.Application.Marketplace;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Infrastructure.Configuration;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BashaHishab.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Validate a supplied connection at startup; permit a database-free foundation shell.
        _ = SqlServerConfiguration.GetOptionalConnectionString(configuration);
        services.AddDbContext<BashaHishabDbContext>(options =>
            options.UseSqlServer(SqlServerConfiguration.GetRequiredConnectionString(configuration)));
        services.AddScoped<IPropertyUnitService, PropertyUnitService>();
        services.AddScoped<IDraftListingService, DraftListingService>();
        services.AddScoped<IListingPublicationService, ListingPublicationService>();
        services.AddScoped<IListingLifecycleService, ListingLifecycleService>();
        services.AddScoped<IListingModerationService, ListingModerationService>();
        services.AddScoped<ISystemOverviewService, SystemOverviewService>();
        services.AddScoped<IPublicListingService, PublicListingService>();
        services.AddScoped(_ => new LocalListingImageStorage(configuration));
        services.AddScoped<IListingImageService, ListingImageService>();
        services.AddScoped<TenancyScope>();
        services.AddScoped<FinancialCommands>();
        services.AddScoped<BashaHishab.Application.Tenancies.ITenancyService, TenancyService>();
        services.AddScoped<BashaHishab.Application.Billing.IBillingService, BillingService>();
        services.AddScoped<BashaHishab.Application.Payments.IPaymentService, PaymentService>();
        services.AddScoped<BashaHishab.Application.Advances.ILedgerService, LedgerService>();
        services.AddScoped<BashaHishab.Application.Maintenance.IMaintenanceService, MaintenanceService>();
        services.AddScoped<BashaHishab.Application.Inquiries.IInquiryService, InquiryService>();
        services.AddScoped<BashaHishab.Application.Reports.IReportService, ReportService>();
        services.AddScoped<BashaHishab.Application.Tenancies.IAgreementService, AgreementService>();

        return services;
    }
}
