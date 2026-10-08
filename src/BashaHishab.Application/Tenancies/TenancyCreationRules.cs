using BashaHishab.Application.Common;

namespace BashaHishab.Application.Tenancies;

public static class TenancyCreationRules
{
    public static ValidationResult Validate(CreateTenancyRequest request)
    {
        var rules = new Rules();
        rules.Id(request.UnitId, "UnitId");
        rules.Text(request.TenantId, "TenantId", 450);
        rules.Date(request.StartDate, "StartDate");
        rules.Money(request.AgreedRent, "AgreedRent");
        rules.Require(request.BillingDay is >= 1 and <= 28, "BillingDay", "range", "Billing day must be between 1 and 28.");
        return rules.Result();
    }
}
