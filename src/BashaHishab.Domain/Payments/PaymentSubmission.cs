namespace BashaHishab.Domain.Payments;

// Persistence data shape; no business workflow is implemented here.
public sealed class PaymentSubmission
{
    public long Id { get; set; }

    public long TenancyId { get; set; }

    public long TargetBillId { get; set; }

    public string SubmittedByUserId { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateOnly PaymentDate { get; set; }

    public string Method { get; set; } = string.Empty;

    public string? ReferenceNote { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? ConfirmationNote { get; set; }

    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

