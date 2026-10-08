using System.Data;
using System.Linq.Expressions;
using BashaHishab.Application.Accounts;
using BashaHishab.Application.Common;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;

using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class PropertyUnitService(BashaHishabDbContext database, IAuthenticatedUserContext currentUser,
    IPropertyUnitValidationService validation, TimeProvider clock) : IPropertyUnitService
{
    private static readonly Expression<Func<Property, OwnerPropertySummary>> PropertySummary = property => new(
        property.Id, property.Name, property.Address, property.Area, property.CityTown, property.CreatedAt);

    // Scope every query before projection, lookup, count or pagination.
    private IQueryable<Property> OwnedProperties(string actorId) => database.Set<Property>().AsNoTracking().Where(x => x.LandlordId == actorId);
    private IQueryable<Unit> OwnedUnits(string actorId, long propertyId) => database.Set<Unit>().AsNoTracking()
        .Where(x => x.PropertyId == propertyId && database.Set<Property>().Any(p => p.Id == x.PropertyId && p.LandlordId == actorId));

    public async Task<PropertyUnitResult<OwnerPropertyPage>> ListPropertiesAsync(PropertyPageRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var check = validation.ValidatePropertyPage(request, actor);
        if (!check.IsValid) return Failed<OwnerPropertyPage>(check);
        var query = OwnedProperties(actor!.UserId);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.Id).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(PropertySummary).ToListAsync(cancellationToken);
        return Success(new OwnerPropertyPage(items, total, request));
    }

    public async Task<PropertyUnitResult<OwnerPropertySummary>> GetPropertyAsync(long propertyId, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var check = validation.ValidateUnitPage(new(propertyId), actor);
        if (!check.IsValid) return Failed<OwnerPropertySummary>(check);
        var property = await OwnedProperties(actor!.UserId).Where(x => x.Id == propertyId).Select(PropertySummary).SingleOrDefaultAsync(cancellationToken);
        return property is null ? Missing<OwnerPropertySummary>() : Success(property);
    }

    public async Task<PropertyUnitResult<OwnerUnitPage>> ListUnitsAsync(UnitPageRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var check = validation.ValidateUnitPage(request, actor);
        if (!check.IsValid) return Failed<OwnerUnitPage>(check);
        var property = await OwnedProperties(actor!.UserId).Where(x => x.Id == request.PropertyId).Select(PropertySummary).SingleOrDefaultAsync(cancellationToken);
        if (property is null) return Missing<OwnerUnitPage>();
        var query = OwnedUnits(actor.UserId, request.PropertyId);
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.Id).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new OwnerUnitSummary(x.Id, x.PropertyId, x.UnitLabel, x.DefaultRent, x.PropertyType, x.Bedrooms,
                x.Bathrooms, x.Size, database.Set<Tenancy>().Any(t => t.UnitId == x.Id && t.Status == "Active"), x.CreatedAt))
            .ToListAsync(cancellationToken);
        return Success(new OwnerUnitPage(property, items, total, request));
    }

    public async Task<PropertyUnitResult<PropertyCreated>> CreatePropertyAsync(PropertyRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = validation.ValidateAccess(actor);
        if (!access.IsValid) return Failed<PropertyCreated>(access);
        var input = validation.ValidateProperty(request, actor!);
        if (!input.IsValid) return Failed<PropertyCreated>(input);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var freshActor = await RevalidateWriterAsync(actor!, cancellationToken);
        var currentAccess = validation.ValidateAccess(freshActor);
        if (!currentAccess.IsValid) return Failed<PropertyCreated>(currentAccess);
        var property = new Property
        {
            LandlordId = freshActor!.UserId,
            Name = request.Name!,
            Address = request.Address!,
            Area = request.Area!,
            CityTown = request.CityTown!,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        database.Add(property);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Success(new PropertyCreated(property.Id));
    }

    public async Task<PropertyUnitResult<UnitCreated>> CreateUnitAsync(UnitRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await currentUser.GetActorAsync(cancellationToken);
        var access = validation.ValidateUnitPage(new(request.PropertyId), actor);
        if (!access.IsValid) return Failed<UnitCreated>(access);
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var freshActor = await RevalidateWriterAsync(actor!, cancellationToken);
        var currentAccess = validation.ValidateAccess(freshActor);
        if (!currentAccess.IsValid) return Failed<UnitCreated>(currentAccess);
        var property = await OwnedProperties(freshActor!.UserId).SingleOrDefaultAsync(x => x.Id == request.PropertyId, cancellationToken);
        if (property is null) return Missing<UnitCreated>();
        var duplicate = await OwnedUnits(freshActor.UserId, property.Id).AnyAsync(x => x.UnitLabel == request.UnitLabel, cancellationToken);
        var check = validation.ValidateUnit(request, new(property.Id, property.LandlordId, duplicate), freshActor);
        if (!check.IsValid) return Failed<UnitCreated>(check);
        var unit = new Unit
        {
            PropertyId = property.Id,
            UnitLabel = request.UnitLabel!,
            DefaultRent = request.DefaultRent!.Value,
            PropertyType = request.PropertyType,
            Bedrooms = request.Bedrooms!.Value,
            Bathrooms = request.Bathrooms!.Value,
            Size = request.Size,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        database.Add(unit);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Success(new UnitCreated(unit.PropertyId, unit.Id));
    }

    private async Task<BusinessActor?> RevalidateWriterAsync(BusinessActor initial, CancellationToken cancellationToken)
    {
        // Fresh database read under the transaction protects authorization until commit.
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == initial.UserId, cancellationToken);
        if (user is null) return null;
        var mapped = AccountIdentityRules.MapActor(user.Id, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled);
        if (!validation.ValidateAccess(mapped).IsValid) return null;
        var tracked = database.Users.Local.FirstOrDefault(x => x.Id == initial.UserId);
        if (tracked is not null) database.Entry(tracked).State = EntityState.Detached;
        var authenticated = await currentUser.GetActorAsync(cancellationToken);
        return authenticated?.UserId == initial.UserId && validation.ValidateAccess(authenticated).IsValid ? authenticated : null;
    }

    private static PropertyUnitResult<T> Success<T>(T value) => new(PropertyUnitOutcome.Success, value, new([]));
    private static PropertyUnitResult<T> Missing<T>() => new(PropertyUnitOutcome.NotFound, default, new([]));
    private static PropertyUnitResult<T> Failed<T>(ValidationResult result) => new(
        result.Issues.Any(x => x.Kind == ValidationIssueKind.Forbidden) ? PropertyUnitOutcome.Forbidden
        : result.Issues.Any(x => x.Kind == ValidationIssueKind.Input) ? PropertyUnitOutcome.Invalid
        : result.Issues.Any(x => x.Code == "duplicate") ? PropertyUnitOutcome.Conflict : PropertyUnitOutcome.Invalid, default, result);
    // Storage/deadlock errors use the existing sanitized handler; transaction disposal
    // rolls back. No simulated success, raw-SQL workaround or blind retry is supplied.
}
