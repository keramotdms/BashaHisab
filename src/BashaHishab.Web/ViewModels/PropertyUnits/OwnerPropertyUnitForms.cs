using System.ComponentModel.DataAnnotations;
using BashaHishab.Application.PropertyUnits;

namespace BashaHishab.Web.ViewModels.PropertyUnits;

public sealed class OwnerPropertyForm
{
    [Required, StringLength(120)] public string Name { get; set; } = string.Empty;
    [Required, StringLength(255)] public string Address { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Area { get; set; } = string.Empty;
    [Required, StringLength(100)] public string CityTown { get; set; } = string.Empty;
}

public sealed class OwnerUnitForm
{
    [Required, StringLength(30)] public string UnitLabel { get; set; } = string.Empty;
    [Required, Range(typeof(decimal), "0", "9999999999.99")] public decimal? DefaultRent { get; set; }
    // Required by the approved blank-preservation rule; MVC's normal string binding
    // would otherwise collapse empty/whitespace input to null.
    [StringLength(100), DisplayFormat(ConvertEmptyStringToNull = false)] public string? PropertyType { get; set; }
    [Required, Range(1, int.MaxValue)] public int? Bedrooms { get; set; }
    [Required, Range(1, int.MaxValue)] public int? Bathrooms { get; set; }
    [Range(1, int.MaxValue)] public int? Size { get; set; }
}

public sealed record OwnerUnitCreateViewModel(OwnerPropertySummary Property, OwnerUnitForm Form);
