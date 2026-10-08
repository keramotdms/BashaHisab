namespace BashaHishab.Domain.Accounts;

// Persistence data shape; no business workflow is implemented here.
public sealed class AccountLifecycleEvent
{
    public long Id { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string? ActorUserId { get; set; }

    public DateTime OccurredAt { get; set; }

    public string? Reason { get; set; }

    public string AccountUserId { get; set; } = string.Empty;

    public string Source { get; set; } = string.Empty;

    public string? OperatorIdentifier { get; set; }

    public string? PreviousRole { get; set; }

    public string? NewRole { get; set; }

    public string? PreviousApproval { get; set; }

    public string? NewApproval { get; set; }

    public bool? PreviousEnabled { get; set; }

    public bool? NewEnabled { get; set; }
}

