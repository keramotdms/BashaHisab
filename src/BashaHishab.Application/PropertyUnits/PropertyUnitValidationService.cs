using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.PropertyUnits;

public sealed class PropertyUnitValidationService : IPropertyUnitValidationService
{
    public ValidationResult ValidateAccess(BusinessActor? actor) => Access(actor).Result();

    public ValidationResult ValidatePropertyPage(PropertyPageRequest request, BusinessActor? actor)
    {
        var rules = Access(actor);
        Page(rules, request.Page, request.PageSize);
        return rules.Result();
    }

    public ValidationResult ValidateUnitPage(UnitPageRequest request, BusinessActor? actor)
    {
        var rules = Access(actor);
        rules.Id(request.PropertyId, nameof(request.PropertyId));
        Page(rules, request.Page, request.PageSize);
        return rules.Result();
    }

    public ValidationResult ValidatePropertyAccess(long propertyId, PropertyContext context, BusinessActor? actor)
    {
        var rules = Access(actor);
        rules.Id(propertyId, "PropertyId");
        rules.Require(propertyId == context.PropertyId, "PropertyId", "context", "Property context does not match.", ValidationIssueKind.BusinessRule);
        rules.Member(actor?.UserId == context.LandlordId);
        return rules.Result();
    }

    public ValidationResult ValidateProperty(PropertyRequest request, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Landlord);
        rules.Text(request.Name, nameof(request.Name), 120);
        rules.Text(request.Address, nameof(request.Address), 255);
        rules.Text(request.Area, nameof(request.Area), 100);
        rules.Text(request.CityTown, nameof(request.CityTown), 100);
        return rules.Result();
    }

    public ValidationResult ValidateUnit(UnitRequest request, PropertyContext context, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Landlord);
        rules.Member(actor.UserId == context.LandlordId);
        rules.Id(request.PropertyId, nameof(request.PropertyId));
        rules.Require(request.PropertyId == context.PropertyId, "PropertyId", "context", "Property context does not match.", ValidationIssueKind.BusinessRule);
        rules.Text(request.UnitLabel, nameof(request.UnitLabel), 30);
        rules.Money(request.DefaultRent, nameof(request.DefaultRent), positive: false);
        rules.Text(request.PropertyType, nameof(request.PropertyType), 100, required: false);
        rules.Require(request.Bedrooms >= 1, nameof(request.Bedrooms), "minimum", "At least one bedroom is required.");
        rules.Require(request.Bathrooms >= 1, nameof(request.Bathrooms), "minimum", "At least one bathroom is required.");
        rules.Require(request.Size is null or > 0, nameof(request.Size), "positive", "Supplied size must be positive whole square feet.");
        rules.Require(!context.UnitLabelAlreadyExists, "UnitLabel", "duplicate", "The unit label is already used in this property.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    private static Rules Access(BusinessActor? actor)
    {
        var rules = new Rules();
        rules.Require(AccountPermissions.Allows(actor, AccountPermissions.Landlord), "Actor", "permission",
            "An approved, enabled Landlord account is required.", ValidationIssueKind.Forbidden);
        return rules;
    }

    private static void Page(Rules rules, int page, int pageSize)
    {
        rules.Require(pageSize is >= 1 and <= 100, "PageSize", "range", "Page size must be between 1 and 100.");
        rules.Require(page >= 1 && (long)(page - 1) * pageSize <= int.MaxValue, "Page", "range", "Use a valid page number.");
    }
}
