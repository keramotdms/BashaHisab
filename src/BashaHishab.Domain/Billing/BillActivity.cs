namespace BashaHishab.Domain.Billing;

// Persistence data shape; no business workflow is implemented here.
public sealed class BillActivity
{
    public long Id { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string ActorUserId { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public string? Reason { get; set; }

    public long BillId { get; set; }

    public long? PaymentId { get; set; }

    public long? AllocationId { get; set; }

    public long? PrepaidEntryId { get; set; }

    public long? AgreementId { get; set; }

    public DateOnly? PreviousDueDate { get; set; }

    public DateOnly? NewDueDate { get; set; }

    public decimal? Amount { get; set; }
}

