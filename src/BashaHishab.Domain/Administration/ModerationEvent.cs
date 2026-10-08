namespace BashaHishab.Domain.Administration;

// Persistence data shape; no business workflow is implemented here.
public sealed class ModerationEvent
{
    public long Id { get; set; }

    public long? ListingId { get; set; }

    public string? AccountUserId { get; set; }

    public string ModeratorUserId { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string? PreviousStatus { get; set; }

    public string? NewStatus { get; set; }

    public bool? PreviousEnabled { get; set; }

    public bool? NewEnabled { get; set; }

    public DateTime OccurredAt { get; set; }
}

