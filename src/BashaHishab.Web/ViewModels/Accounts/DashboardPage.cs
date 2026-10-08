using BashaHishab.Application.Marketplace;
using BashaHishab.Application.PropertyUnits;
using BashaHishab.Domain.Accounts;

namespace BashaHishab.Web.ViewModels.Accounts;

public sealed record DashboardPage(BusinessActor Actor, OwnerPropertyPage? Properties = null,
    DraftPage? Drafts = null, OwnerListingStatePage? Listings = null,
    BashaHishab.Application.Reports.RentalOverview? Rental = null);
