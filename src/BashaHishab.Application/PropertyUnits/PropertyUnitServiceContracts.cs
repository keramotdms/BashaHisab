using BashaHishab.Application.Common;

namespace BashaHishab.Application.PropertyUnits;

public sealed record PropertyPageRequest(int Page = 1, int PageSize = 25);
public sealed record UnitPageRequest(long PropertyId, int Page = 1, int PageSize = 25);
public sealed record OwnerPropertySummary(long Id, string Name, string Address, string Area, string CityTown, DateTime CreatedAt);
public sealed record OwnerUnitSummary(long Id, long PropertyId, string UnitLabel, decimal DefaultRent, string? PropertyType,
    int Bedrooms, int Bathrooms, int? Size, bool IsOccupied, DateTime CreatedAt);
public sealed record OwnerPropertyPage(IReadOnlyList<OwnerPropertySummary> Items, long Total, PropertyPageRequest Query);
public sealed record OwnerUnitPage(OwnerPropertySummary Property, IReadOnlyList<OwnerUnitSummary> Items, long Total, UnitPageRequest Query);
public sealed record PropertyCreated(long PropertyId);
public sealed record UnitCreated(long PropertyId, long UnitId);

public enum PropertyUnitOutcome { Success, Invalid, Forbidden, NotFound, Conflict }
public sealed record PropertyUnitResult<T>(PropertyUnitOutcome Outcome, T? Data, ValidationResult Validation)
{
    public bool Succeeded => Outcome == PropertyUnitOutcome.Success;
}

public interface IPropertyUnitService
{
    Task<PropertyUnitResult<OwnerPropertyPage>> ListPropertiesAsync(PropertyPageRequest request, CancellationToken cancellationToken = default);
    Task<PropertyUnitResult<OwnerPropertySummary>> GetPropertyAsync(long propertyId, CancellationToken cancellationToken = default);
    Task<PropertyUnitResult<OwnerUnitPage>> ListUnitsAsync(UnitPageRequest request, CancellationToken cancellationToken = default);
    Task<PropertyUnitResult<PropertyCreated>> CreatePropertyAsync(PropertyRequest request, CancellationToken cancellationToken = default);
    Task<PropertyUnitResult<UnitCreated>> CreateUnitAsync(UnitRequest request, CancellationToken cancellationToken = default);
}
