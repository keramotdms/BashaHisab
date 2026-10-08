using BashaHishab.Application.Accounts;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Web.ViewModels.PropertyUnits;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Route("owner/properties")]
[Authorize(Policy = AccountPermissions.Landlord)]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class OwnerPropertiesController : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] PropertyPageRequest query, [FromServices] IPropertyUnitService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListPropertiesAsync(query, cancellationToken);
        return result.Succeeded ? View("~/Views/PropertyUnits/Properties.cshtml", result.Data) : Failure(result.Outcome);
    }

    [HttpGet("create")]
    public IActionResult Create() => View("~/Views/PropertyUnits/CreateProperty.cshtml", new OwnerPropertyForm());

    [HttpPost("create")]
    public async Task<IActionResult> Create(OwnerPropertyForm form, [FromServices] IPropertyUnitService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { Response.StatusCode = 400; return View("~/Views/PropertyUnits/CreateProperty.cshtml", form); }
        var result = await service.CreatePropertyAsync(new(form.Name, form.Address, form.Area, form.CityTown), cancellationToken);
        if (result.Succeeded) return RedirectToAction(nameof(Units), new { propertyId = result.Data!.PropertyId });
        if (result.Outcome is PropertyUnitOutcome.Forbidden or PropertyUnitOutcome.NotFound) return Failure(result.Outcome);
        AddErrors(result.Validation);
        Response.StatusCode = result.Outcome == PropertyUnitOutcome.Conflict ? 409 : 400;
        return View("~/Views/PropertyUnits/CreateProperty.cshtml", form);
    }

    [HttpGet("{propertyId:long}/units")]
    public async Task<IActionResult> Units([FromRoute] long propertyId, [FromQuery] int? page, [FromQuery] int? pageSize,
        [FromServices] IPropertyUnitService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.ListUnitsAsync(new(propertyId, page ?? 1, pageSize ?? 25), cancellationToken);
        return result.Succeeded ? View("~/Views/PropertyUnits/Units.cshtml", result.Data) : Failure(result.Outcome);
    }

    [HttpGet("{propertyId:long}/units/create")]
    public Task<IActionResult> CreateUnit([FromRoute] long propertyId, [FromServices] IPropertyUnitService service, CancellationToken cancellationToken) =>
        UnitFormView(propertyId, new(), service, cancellationToken);

    [HttpPost("{propertyId:long}/units/create")]
    public async Task<IActionResult> CreateUnit([FromRoute] long propertyId, OwnerUnitForm form,
        [FromServices] IPropertyUnitService service, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { Response.StatusCode = 400; return await UnitFormView(propertyId, form, service, cancellationToken); }
        // Parent identity comes only from the route; ownership is validated in the service.
        var result = await service.CreateUnitAsync(new(propertyId, form.UnitLabel, form.DefaultRent, form.PropertyType,
            form.Bedrooms, form.Bathrooms, form.Size), cancellationToken);
        if (result.Succeeded) return RedirectToAction(nameof(Units), new { propertyId = result.Data!.PropertyId });
        if (result.Outcome is PropertyUnitOutcome.Forbidden or PropertyUnitOutcome.NotFound) return Failure(result.Outcome);
        AddErrors(result.Validation);
        Response.StatusCode = result.Outcome == PropertyUnitOutcome.Conflict ? 409 : 400;
        return await UnitFormView(propertyId, form, service, cancellationToken);
    }

    private async Task<IActionResult> UnitFormView(long propertyId, OwnerUnitForm form, IPropertyUnitService service, CancellationToken cancellationToken)
    {
        var property = await service.GetPropertyAsync(propertyId, cancellationToken);
        return property.Succeeded ? View("~/Views/PropertyUnits/CreateUnit.cshtml", new OwnerUnitCreateViewModel(property.Data!, form)) : Failure(property.Outcome);
    }

    private void AddErrors(BashaHishab.Application.Common.ValidationResult result)
    {
        foreach (var issue in result.Issues) ModelState.AddModelError(string.Empty, issue.Message);
    }

    private IActionResult Failure(PropertyUnitOutcome outcome) => outcome switch
    {
        PropertyUnitOutcome.Forbidden => Forbid(),
        PropertyUnitOutcome.NotFound => NotFound(),
        PropertyUnitOutcome.Conflict => StatusCode(409),
        _ => BadRequest()
    };
}
