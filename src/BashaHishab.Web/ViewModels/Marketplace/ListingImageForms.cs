using System.ComponentModel.DataAnnotations;
using BashaHishab.Application.Marketplace;

namespace BashaHishab.Web.ViewModels.Marketplace;

public sealed class ListingImageUploadForm
{
    [Required] public IFormFile? File { get; set; }
    [StringLength(500)] public string? Caption { get; set; }
}
public sealed record OwnerImageAlbumView(OwnerImageAlbum Album);
