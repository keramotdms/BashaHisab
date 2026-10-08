namespace BashaHishab.Domain.Maintenance;

// Persistence data shape; no business workflow is implemented here.
public sealed class MaintenanceUpdate
{
    public long Id { get; set; }

    public long RequestId { get; set; }

    public string ActorUserId { get; set; } = string.Empty;

    public string? FromStatus { get; set; }

    public string ToStatus { get; set; } = string.Empty;

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}

