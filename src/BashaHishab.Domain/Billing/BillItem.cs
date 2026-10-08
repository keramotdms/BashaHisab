namespace BashaHishab.Domain.Billing;

// Persistence data shape; no business workflow is implemented here.
public sealed class BillItem
{
    public long Id { get; set; }

    public long BillId { get; set; }

    public string ChargeType { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

