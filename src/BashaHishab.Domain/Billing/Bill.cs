namespace BashaHishab.Domain.Billing;

// Persistence data shape; no business workflow is implemented here.
public sealed class Bill
{
    public long Id { get; set; }

    public long TenancyId { get; set; }

    public DateOnly BillingMonth { get; set; }

    public DateOnly DueDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

