using System.ComponentModel.DataAnnotations;

namespace BashaHishab.Web.ViewModels.Marketplace;

public sealed class ListingModerationForm
{
    [Required, StringLength(24)] public string? ExpectedVersion { get; set; }
    [Required, StringLength(500)] public string? Reason { get; set; }
}
