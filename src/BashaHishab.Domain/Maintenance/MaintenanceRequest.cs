namespace BashaHishab.Domain.Maintenance;

// Persistence data shape; no business workflow is implemented here.
public sealed class MaintenanceRequest
{
    public long Id { get; set; }

    public long TenancyId { get; set; }

    public string OpenedByUserId { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

