using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Application.Marketplace;

public sealed class ImageValidationService : IImageValidationService
{
    public string? NormalizeCaption(string? caption) => string.IsNullOrWhiteSpace(caption) ? null : caption;

    public ValidationResult ValidateMetadata(ImageMetadataRequest request, ImageValidationContext context, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Landlord);
        rules.Member(actor.UserId == context.LandlordId);
        rules.Id(request.ListingId, nameof(request.ListingId));
        rules.Require(request.ListingId == context.ListingId, "ListingId", "context", "Listing context does not match.", ValidationIssueKind.BusinessRule);
        rules.Text(NormalizeCaption(request.Caption), nameof(request.Caption), 500, required: false);
        rules.Require(request.FileSizeBytes is > 0 and <= 4194304, "FileSizeBytes", "size", "Image size must be between 1 and 4,194,304 bytes.");
        rules.Require(context.DecodedFormat.HasValue && Enum.IsDefined(context.DecodedFormat.Value), "FileFormat", "format", "A verified JPEG or PNG format is required.");
        rules.Require(context.ActiveImageCount is >= 0 and <= 4 &&
            (context.IsReplacement ? context.ActiveImageCount > 0 : context.ActiveImageCount < 4),
            "Images", "count", "The operation must preserve the four-image maximum.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    public ValidationResult ValidateOrder(ImageOrderRequest request, ImageOrderContext context, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Landlord);
        rules.Member(actor.UserId == context.LandlordId);
        rules.Id(request.ListingId, nameof(request.ListingId));
        rules.Require(request.ListingId == context.ListingId, "ListingId", "context", "Listing context does not match.", ValidationIssueKind.BusinessRule);
        rules.Require(context.ActiveImageIds.Count <= 4, "Images", "count", "Active image count is invalid.", ValidationIssueKind.BusinessRule);
        rules.Require(request.ImageIds is { } ids && ids.All(x => x > 0) && ids.Distinct().Count() == ids.Count
            && ids.Order().SequenceEqual(context.ActiveImageIds.Order()), "ImageIds", "order", "Supply each active image once, in the requested order.");
        return rules.Result();
    }
}
