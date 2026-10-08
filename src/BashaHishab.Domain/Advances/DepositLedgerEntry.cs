namespace BashaHishab.Domain.Advances;

// Persistence data shape; no business workflow is implemented here.
public sealed class DepositLedgerEntry
{
    public long Id { get; set; }

    public long TenancyId { get; set; }

    public string EntryType { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string RecordedByUserId { get; set; } = string.Empty;

    public string? Note { get; set; }

    public DateTime RecordedAt { get; set; }
}

