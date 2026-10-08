using BashaHishab.Application.Marketplace;

namespace BashaHishab.Web.ViewModels.Marketplace;

// Null results means invalid input; it is never a simulated successful empty database query.
public sealed record PublicListingBrowse(PublicListingQuery Query, PublicListingPage? Results);
