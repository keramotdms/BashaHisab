namespace BashaHishab.Domain.Marketplace;

// Persistence data shape; no business workflow is implemented here.
public sealed class ListingImage
{
    public long Id { get; set; }

    public long ListingId { get; set; }

    public string StorageKey { get; set; } = string.Empty;

    public string FileFormat { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public byte DisplayOrder { get; set; }

    public string? Caption { get; set; }

    public DateTime CreatedAt { get; set; }
}

