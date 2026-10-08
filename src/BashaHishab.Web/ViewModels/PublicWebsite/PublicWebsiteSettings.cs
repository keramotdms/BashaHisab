using System.Net.Mail;

namespace BashaHishab.Web.ViewModels.PublicWebsite;

// Public presentation settings only; never use request Host as a trusted canonical origin.
public sealed record PublicWebsiteSettings(string OperatorName, string? SupportEmail, string? PrivacyEmail, Uri? BaseUrl)
{
    public static PublicWebsiteSettings From(IConfiguration configuration)
    {
        var section = configuration.GetSection("PublicWebsite");
        var support = Email(section["SupportEmail"]);
        var url = section["BaseUrl"];
        Uri? origin = Uri.TryCreate(url, UriKind.Absolute, out var parsed)
            && parsed.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(parsed.UserInfo)
            && string.IsNullOrEmpty(parsed.Query) && string.IsNullOrEmpty(parsed.Fragment)
            && parsed.AbsolutePath == "/" ? parsed : null;
        return new(section["OperatorName"]?.Trim() is { Length: > 0 } name ? name : "BashaHishab",
            support, Email(section["PrivacyEmail"]) ?? support, origin);
    }

    private static string? Email(string? value) => !string.IsNullOrWhiteSpace(value)
        && MailAddress.TryCreate(value.Trim(), out var address) && address.Address == value.Trim()
        ? address.Address : null;
}
