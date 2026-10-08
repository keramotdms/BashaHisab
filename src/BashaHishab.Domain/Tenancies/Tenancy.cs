namespace BashaHishab.Domain.Tenancies;

// Persistence data shape; no business workflow is implemented here.
public sealed class Tenancy
{
    public long Id { get; set; }

    public long UnitId { get; set; }

    public string TenantId { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public decimal AgreedRent { get; set; }

    public byte BillingDay { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

