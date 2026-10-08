namespace BashaHishab.Domain.Tenancies;

// Persistence data shape; no business workflow is implemented here.
public sealed class TenancyAgreement
{
    public long Id { get; set; }

    public long TenancyId { get; set; }

    public string Kind { get; set; } = string.Empty;

    public string AgreementText { get; set; } = string.Empty;

    public string InitiatedByUserId { get; set; } = string.Empty;

    public string LandlordPartyId { get; set; } = string.Empty;

    public string TenantPartyId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public long? BillId { get; set; }

    public DateOnly? PreviousDueDate { get; set; }

    public DateOnly? ProposedDueDate { get; set; }

    public string? ExpectedTenancyStatus { get; set; }

    public DateTime? AppliedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

