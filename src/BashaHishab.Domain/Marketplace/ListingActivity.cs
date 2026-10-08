namespace BashaHishab.Domain.Marketplace;

// Persistence data shape; no business workflow is implemented here.
public sealed class ListingActivity
{
    public long Id { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string ActorUserId { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public string? Reason { get; set; }

    public long ListingId { get; set; }

    public string? PreviousStatus { get; set; }

    public string? NewStatus { get; set; }
}

