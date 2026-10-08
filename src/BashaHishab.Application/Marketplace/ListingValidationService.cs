using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.Application.Marketplace;

public sealed class ListingValidationService : IListingValidationService
{
    public ValidationResult ValidateDetails(ListingRequest request, ListingContext context, BusinessActor actor)
    {
        var rules = Details(request, context, actor);
        return rules.Result();
    }

    public ValidationResult ValidatePublish(ListingRequest request, ListingContext context, BusinessActor actor)
    {
        var rules = Details(request, context, actor);
        rules.Require(!context.HasActiveTenancy, "UnitId", "occupied", "Only a vacant unit may be published.", ValidationIssueKind.BusinessRule);
        rules.Require(!context.HasOtherPublishedListing, "UnitId", "published", "Another listing for the unit is already Published.", ValidationIssueKind.BusinessRule);
        rules.Require(context.Status != ListingStatus.Hidden, "Status", "hidden", "Admin must restore a Hidden listing before owner publication.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    public ListingVisibility GetPublicVisibility(PublicListingContext context, DateOnly businessDate) => new(
        context.Status == ListingStatus.Published && !context.HasActiveTenancy
        && context.Availability == ListingAvailability.Available && context.AvailableFrom is { } date && date <= businessDate);

    private static Rules Details(ListingRequest request, ListingContext context, BusinessActor actor)
    {
        var rules = new Rules();
        rules.Actor(actor, AccountRole.Landlord);
        rules.Member(actor.UserId == context.LandlordId);
        rules.Id(request.UnitId, nameof(request.UnitId));
        rules.Require(request.UnitId == context.UnitId, "UnitId", "context", "Unit context does not match.", ValidationIssueKind.BusinessRule);
        rules.Known(context.Status, "Status");
        rules.Text(request.Title, nameof(request.Title), 200);
        rules.Text(request.Description, nameof(request.Description));
        rules.Money(request.AdvertisedRent, nameof(request.AdvertisedRent));
        rules.Known(request.Availability, nameof(request.Availability));
        if (request.Availability == ListingAvailability.Available) rules.Date(request.AvailableFrom, nameof(request.AvailableFrom));
        rules.Require(request.Audiences is { Count: >= 1 and <= 4 }, "Audiences", "count", "Choose at least one of the four approved audiences.");
        if (request.Audiences is { } audiences)
        {
            rules.Require(audiences.Distinct().Count() == audiences.Count, "Audiences", "duplicate", "Audience selections must be distinct.");
            foreach (var audience in audiences) rules.Known(audience, "Audiences");
        }
        return rules;
    }
}
