using System.ComponentModel.DataAnnotations;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Web.ViewModels.Marketplace;

public sealed class DraftListingForm
{
    [Required, StringLength(200)] public string? Title { get; set; }
    [Required] public string? Description { get; set; }
    [Required, Range(typeof(decimal), "0.01", "9999999999.99")]
    public decimal? AdvertisedRent { get; set; }
    [EnumDataType(typeof(ListingAvailability))] public ListingAvailability Availability { get; set; } = ListingAvailability.Available;
    [DataType(DataType.Date)] public DateOnly? AvailableFrom { get; set; }
    public List<ListingAudienceType> Audiences { get; set; } = [];
    [StringLength(24)] public string? ExpectedVersion { get; set; }

    public ListingRequest Creation(long unitId) => new(unitId, Title, Description, AdvertisedRent, Availability, AvailableFrom, Audiences);
    public DraftUpdateRequest Update() => new(ExpectedVersion, Title, Description, AdvertisedRent, Availability, AvailableFrom, Audiences);
    public static DraftListingForm From(DraftDetails draft) => new()
    {
        Title = draft.Title,
        Description = draft.Description,
        AdvertisedRent = draft.AdvertisedRent,
        Availability = draft.Availability,
        AvailableFrom = draft.AvailableFrom,
        Audiences = draft.Audiences.ToList(),
        ExpectedVersion = draft.ExpectedVersion
    };
}
public sealed record DraftFormPage(DraftUnit Unit, DraftListingForm Form, long? ListingId = null);
