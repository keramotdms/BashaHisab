using System.ComponentModel.DataAnnotations;

namespace BashaHishab.Web.ViewModels.Marketplace;

public sealed class ListingPublicationForm
{
    [Required, StringLength(24)] public string? ExpectedVersion { get; set; }
}
