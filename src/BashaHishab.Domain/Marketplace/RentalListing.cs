namespace BashaHishab.Domain.Marketplace;

// Persistence data shape; no business workflow is implemented here.
public sealed class RentalListing
{
    public long Id { get; set; }

    public long UnitId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal AdvertisedRent { get; set; }

    public string Status { get; set; } = string.Empty;

    public string AvailabilityStatus { get; set; } = string.Empty;

    public DateOnly? AvailableFrom { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

