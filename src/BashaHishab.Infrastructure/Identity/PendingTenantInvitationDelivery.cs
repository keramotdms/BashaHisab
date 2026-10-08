using BashaHishab.Application.Accounts;

namespace BashaHishab.Infrastructure.Identity;

// No provider is approved yet. Never simulate a sent invitation or print its secure link.
public sealed class PendingTenantInvitationDelivery : ITenantInvitationDelivery
{
    public bool IsConfigured => false;
    public Task SendAsync(string recipientEmail, Uri setupLink, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("An approved tenant invitation email provider must be configured before delivery.");
}
