namespace BashaHishab.Domain.Payments;

// Persistence data shape; no business workflow is implemented here.
public sealed class FinancialCommandResult
{
    public long Id { get; set; }

    public string ActorUserId { get; set; } = string.Empty;

    public string Operation { get; set; } = string.Empty;

    public Guid IdempotencyKey { get; set; }

    public long TenancyId { get; set; }

    public long? RequestPaymentId { get; set; }

    public long? RequestBillId { get; set; }

    public byte[] RequestFingerprint { get; set; } = [];

    public string ProcessingStatus { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }

    public long? ResultPaymentId { get; set; }

    public long? ResultPrepaidEntryId { get; set; }

    public long? ResultDepositEntryId { get; set; }
}

