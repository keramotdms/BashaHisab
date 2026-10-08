using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.PropertyUnits;

public sealed record PropertyRequest(string? Name, string? Address, string? Area, string? CityTown);
public sealed record UnitRequest(long PropertyId, string? UnitLabel, decimal? DefaultRent,
    string? PropertyType, int? Bedrooms, int? Bathrooms, int? Size);
public sealed record PropertyContext(long PropertyId, string LandlordId, bool UnitLabelAlreadyExists);

public interface IPropertyUnitValidationService
{
    ValidationResult ValidateAccess(BusinessActor? actor);
    ValidationResult ValidatePropertyPage(PropertyPageRequest request, BusinessActor? actor);
    ValidationResult ValidateUnitPage(UnitPageRequest request, BusinessActor? actor);
    ValidationResult ValidatePropertyAccess(long propertyId, PropertyContext context, BusinessActor? actor);
    ValidationResult ValidateProperty(PropertyRequest request, BusinessActor actor);
    ValidationResult ValidateUnit(UnitRequest request, PropertyContext context, BusinessActor actor);
}
