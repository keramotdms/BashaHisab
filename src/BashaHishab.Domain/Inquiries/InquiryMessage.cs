namespace BashaHishab.Domain.Inquiries;

// Persistence data shape; no business workflow is implemented here.
public sealed class InquiryMessage
{
    public long Id { get; set; }

    public long InquiryId { get; set; }

    public string SenderUserId { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }
}

