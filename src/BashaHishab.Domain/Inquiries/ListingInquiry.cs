namespace BashaHishab.Domain.Inquiries;

// Persistence data shape; no business workflow is implemented here.
public sealed class ListingInquiry
{
    public long Id { get; set; }

    public long ListingId { get; set; }

    public string TenantUserId { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

