using BashaHishab.Application.Common;
using BashaHishab.Application.Tenancies;

namespace BashaHishab.Application.Inquiries;

public sealed record InquiryView(long Id, long ListingId, string Title, string Status, string ListingStatus, string Version);
public sealed record InquiryMessageView(string Sender, string Body, DateTime SentAt);
public sealed record InquiryDetails(InquiryView Inquiry, IReadOnlyList<InquiryMessageView> Messages, IReadOnlyList<ActivityView> History, int Page, long TotalMessages);
public interface IInquiryService
{
    Task<ModuleResult<ModulePage<InquiryView>>> ListAsync(int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<InquiryDetails>> GetAsync(long id, int page, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> CreateAsync(long listingId, string body, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> PostAsync(long id, string body, string version, CancellationToken cancellationToken = default);
    Task<ModuleResult<long>> TransitionAsync(long id, bool reopen, string version, CancellationToken cancellationToken = default);
}
public static class InquiryRules
{
    public static ValidationResult Body(string? body) => string.IsNullOrWhiteSpace(body) || body.Length > 2000
        ? ModuleRules.Error("Body", "message", "Enter a nonblank message of at most 2000 characters.") : new([]);
}
