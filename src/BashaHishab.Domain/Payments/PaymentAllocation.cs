namespace BashaHishab.Domain.Payments;

// Persistence data shape; no business workflow is implemented here.
public sealed class PaymentAllocation
{
    public long Id { get; set; }

    public long PaymentId { get; set; }

    public long BillId { get; set; }

    public decimal Amount { get; set; }
}

