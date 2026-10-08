namespace BashaHishab.Domain.Tenancies;

// Persistence data shape; no business workflow is implemented here.
public sealed class AgreementAcceptance
{
    public long AgreementId { get; set; }

    public string ParticipantUserId { get; set; } = string.Empty;

    public DateTime AcceptedAt { get; set; }
}

