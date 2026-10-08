namespace BashaHishab.Domain.Tenancies;

// Persistence data shape; no business workflow is implemented here.
public sealed class TenancyActivity
{
    public long Id { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string ActorUserId { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public string? Reason { get; set; }

    public long TenancyId { get; set; }

    public string? PreviousStatus { get; set; }

    public string? NewStatus { get; set; }

    public long? AgreementId { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }
}

