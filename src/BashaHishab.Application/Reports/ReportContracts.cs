using BashaHishab.Application.Common;

namespace BashaHishab.Application.Reports;

public sealed record CollectionsReport(DateOnly Month, decimal ConfirmedPayments, decimal PrepaidReceived, decimal PrepaidRefunded,
    decimal DepositsReceived, decimal DepositsRefunded)
{
    public decimal GrossRentalCollections => ConfirmedPayments + PrepaidReceived;
}
public sealed record PayoutWarning(long TenancyId, string Property, string Unit, decimal PrepaidRemaining, decimal DepositRemaining, DateTime? ClosedAt);
public sealed record RentalOverview(long ActiveTenancies, long OpenMaintenance, decimal OutstandingBills, decimal PrepaidBalance, decimal DepositBalance);
public interface IReportService
{
    Task<ModuleResult<CollectionsReport>> CollectionsAsync(DateOnly month, CancellationToken cancellationToken = default);
    Task<ModuleResult<ModulePage<PayoutWarning>>> WarningsAsync(int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<RentalOverview>> OverviewAsync(CancellationToken cancellationToken = default);
}
public static class ReportRules
{
    public static (DateTime Start, DateTime End) MonthUtc(DateOnly month)
    {
        if (month.Day != 1 || month.Year >= 9999) throw new ArgumentOutOfRangeException(nameof(month));
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
        return (TimeZoneInfo.ConvertTimeToUtc(month.ToDateTime(TimeOnly.MinValue), zone), TimeZoneInfo.ConvertTimeToUtc(month.AddMonths(1).ToDateTime(TimeOnly.MinValue), zone));
    }
}
