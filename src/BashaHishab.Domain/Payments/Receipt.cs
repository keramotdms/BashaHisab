namespace BashaHishab.Domain.Payments;

// Persistence data shape; no business workflow is implemented here.
public sealed class Receipt
{
    public long Id { get; set; }

    public long PaymentId { get; set; }

    public string ReceiptNumber { get; set; } = string.Empty;

    public DateTime IssuedAt { get; set; }

    public decimal ConfirmedAmount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;

    public string TenantNameSnapshot { get; set; } = string.Empty;

    public string LandlordNameSnapshot { get; set; } = string.Empty;

    public string PropertyNameSnapshot { get; set; } = string.Empty;

    public string UnitLabelSnapshot { get; set; } = string.Empty;

    public string BillDescriptionSnapshot { get; set; } = string.Empty;

    public DateOnly BillingMonthSnapshot { get; set; }
}

