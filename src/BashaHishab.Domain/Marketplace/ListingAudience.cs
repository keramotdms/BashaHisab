namespace BashaHishab.Domain.Marketplace;

// Persistence data shape; no business workflow is implemented here.
public sealed class ListingAudience
{
    public long ListingId { get; set; }

    public string Audience { get; set; } = string.Empty;
}

