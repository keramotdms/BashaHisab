# Final project tree

## Isolated frontend visual preview

```text
src/BashaHishab.Web/
├── Controllers/DesignPreviewController.cs
├── ViewModels/Design/DesignCatalog.cs
├── Views/Design/                 Index.cshtml, Page.cshtml
├── Views/Shared/Components/Design/
│   ├── DesignShell.razor         Shared preview navigation and layout
│   ├── DesignContent.razor       Role-specific screen compositions
│   ├── DesignHomes.razor         Fictional marketplace cards
│   ├── DesignWizard.razor        Guided creation preview
│   ├── DesignVerification.razor  Private evidence placeholders
│   ├── DesignMoney.razor         Financial presentation examples
│   ├── DesignRecords.razor       Review and record lists
│   └── DesignInformation.razor   Public informational content
└── wwwroot/design/               preview.css, preview.js
scripts/export-design-preview.ps1
tests/BashaHishab.IntegrationTests/DesignPreviewTests.cs
docs/frontend-visual-preview.md
artifacts/design-preview/         Generated offline site and ZIP; ignored by Git
```

These anonymous, noindex preview pages use only explicitly fictional fixtures. They do not replace authenticated application screens or introduce persistence.

## Rental-module increment

All additions use the existing approved project/folder boundaries. No separate API project or persistence layer was introduced. Added implementation files:

```text
src/
├── BashaHishab.Application/
│   ├── Accounts/             TenantOnboardingContracts.cs, DemoFixtureRules.cs
│   ├── Administration/       RoleChangeContracts.cs
│   ├── Common/               ModuleResult.cs
│   ├── Tenancies/            TenancyServiceContracts.cs, TenancyCreationRules.cs, AgreementContracts.cs
│   ├── Billing/              BillingServiceContracts.cs
│   ├── Payments/             PaymentServiceContracts.cs
│   ├── Advances/             LedgerServiceContracts.cs
│   ├── Maintenance/          MaintenanceServiceContracts.cs
│   ├── Inquiries/            InquiryContracts.cs
│   └── Reports/              ReportContracts.cs
├── BashaHishab.Infrastructure/
│   ├── Identity/             TenantOnboardingService.cs, PendingTenantInvitationDelivery.cs, RoleChangeService.cs
│   └── Persistence/          TenancyScope.cs, FinancialCommands.cs, TenancyService.cs, BillingService.cs,
│                             PaymentService.cs, LedgerService.cs, MaintenanceService.cs, InquiryService.cs,
│                             AgreementService.cs, ReportService.cs
└── BashaHishab.Web/
    ├── Controllers/          ModuleController.cs, TenanciesController.cs, BillingController.cs,
    │                         PaymentsController.cs, AdvancesController.cs, MaintenanceController.cs,
    │                         InquiriesController.cs, ReportsController.cs, AgreementsController.cs,
    │                         OwnerTenantsController.cs, TenantSetupController.cs, AdminRoleChangesController.cs
    ├── Security/             DemoFixtureCommand.cs
    └── Views/                Tenancies/, Billing/, Payments/, Advances/, Maintenance/, Inquiries/, Reports/;
                              Accounts/TenantSetup.cshtml; Shared/ModuleError.cshtml, ModuleHistory.cshtml,
                              ModulePagination.cshtml
tests/
├── BashaHishab.UnitTests/         RentalModuleRulesTests.cs, DemoFixtureRulesTests.cs
└── BashaHishab.IntegrationTests/  RentalModuleIntegrationTests.cs, RentalModuleSqlTests.cs
docs/
└── rental-modules.md
```

Existing validation/DI, dashboard/navigation, approved Admin account and public/owner unit views were integrated with these modules. The complete earlier foundation tree follows; generated output is still excluded.

Current approved layered MVC structure, including the explicit operator-run initial Admin bootstrap command. Generated output, tool caches, runtime storage and placeholder markers are omitted.

```text
BashaHishab/
├── .config/
│   └── dotnet-tools.json
├── docs/
│   ├── acceptance/
│   │   └── README.md
│   ├── api/
│   │   └── README.md
│   ├── database/
│   │   ├── consolidated-review.md
│   │   ├── initial-schema.sql
│   │   ├── local-sqlserver.md
│   │   ├── README.md
│   │   ├── rollback-initial-schema.sql
│   │   ├── schema.md
│   │   └── verification.md
│   ├── decisions/
│   │   └── README.md
│   ├── research/
│   │   └── README.md
│   ├── admin-accounts.md
│   ├── account-deletion-scope.md
│   ├── admin-bootstrap.md
│   ├── admin-listing-moderation.md
│   ├── admin-system-overview.md
│   ├── architecture.md
│   ├── authentication.md
│   ├── backend-services.md
│   ├── database-design.md
│   ├── foundation-checks.md
│   ├── foundation.md
│   ├── frontend-design.md
│   ├── dashboard-modules.md
│   ├── premium-ui-review.md
│   ├── listing-images.md
│   ├── owner-draft-listings.md
│   ├── owner-listing-lifecycle.md
│   ├── owner-listing-publication.md
│   ├── owner-properties-units.md
│   ├── PRD.md
│   ├── project-tree.md
│   ├── proposal.md
│   ├── public-listings.md
│   ├── setup.md
│   └── testing.md
├── infrastructure/
│   ├── backups/
│   │   └── README.md
│   ├── environments/
│   │   ├── development.env.example
│   │   └── production.env.example
│   ├── hosting/
│   │   └── README.md
│   └── local/
│       └── README.md
├── scripts/
│   ├── check.ps1
│   ├── dotnet.ps1
│   ├── restore-frontend.ps1
│   ├── verify-sqlserver.ps1
│   └── verify-structure.ps1
├── src/
│   ├── BashaHishab.Application/
│   │   ├── Abstractions/
│   │   ├── Accounts/
│   │   │   ├── AccountIdentityRules.cs
│   │   │   ├── AccountPermissions.cs
│   │   │   ├── AdminBootstrap.cs
│   │   │   └── AuthenticationContracts.cs
│   │   ├── Administration/
│   │   │   ├── AccountAdministrationContracts.cs
│   │   │   ├── AccountAdministrationValidationService.cs
│   │   │   ├── ListingModerationContracts.cs
│   │   │   └── SystemOverviewContracts.cs
│   │   ├── Advances/
│   │   │   ├── LedgerContracts.cs
│   │   │   └── LedgerValidationService.cs
│   │   ├── Billing/
│   │   │   ├── BillingContracts.cs
│   │   │   └── BillingValidationService.cs
│   │   ├── Common/
│   │   │   ├── Rules.cs
│   │   │   ├── TenancyContext.cs
│   │   │   └── ValidationResult.cs
│   │   ├── Inquiries/
│   │   ├── Maintenance/
│   │   │   ├── MaintenanceContracts.cs
│   │   │   └── MaintenanceValidationService.cs
│   │   ├── Marketplace/
│   │   │   ├── DraftListingContracts.cs
│   │   │   ├── ImageValidationService.cs
│   │   │   ├── ListingContracts.cs
│   │   │   ├── ListingImageServiceContracts.cs
│   │   │   ├── ListingLifecycleContracts.cs
│   │   │   ├── ListingPublicationContracts.cs
│   │   │   ├── ListingValidationService.cs
│   │   │   └── PublicListingContracts.cs
│   │   ├── Payments/
│   │   │   ├── PaymentContracts.cs
│   │   │   └── PaymentValidationService.cs
│   │   ├── PropertyUnits/
│   │   │   ├── PropertyUnitContracts.cs
│   │   │   ├── PropertyUnitServiceContracts.cs
│   │   │   └── PropertyUnitValidationService.cs
│   │   ├── Reports/
│   │   ├── Tenancies/
│   │   │   ├── TenancyContracts.cs
│   │   │   └── TenancyValidationService.cs
│   │   ├── BashaHishab.Application.csproj
│   │   └── packages.lock.json
│   ├── BashaHishab.Domain/
│   │   ├── Accounts/
│   │   │   ├── AccountLifecycleEvent.cs
│   │   │   └── AccountTypes.cs
│   │   ├── Administration/
│   │   │   └── ModerationEvent.cs
│   │   ├── Advances/
│   │   │   ├── DepositLedgerEntry.cs
│   │   │   ├── LedgerTypes.cs
│   │   │   └── PrepaidLedgerEntry.cs
│   │   ├── Billing/
│   │   │   ├── Bill.cs
│   │   │   ├── BillActivity.cs
│   │   │   ├── BillingTypes.cs
│   │   │   └── BillItem.cs
│   │   ├── Inquiries/
│   │   │   ├── InquiryActivity.cs
│   │   │   ├── InquiryMessage.cs
│   │   │   └── ListingInquiry.cs
│   │   ├── Maintenance/
│   │   │   ├── MaintenanceRequest.cs
│   │   │   ├── MaintenanceTypes.cs
│   │   │   └── MaintenanceUpdate.cs
│   │   ├── Marketplace/
│   │   │   ├── ListingActivity.cs
│   │   │   ├── ListingAudience.cs
│   │   │   ├── ListingImage.cs
│   │   │   ├── ListingTypes.cs
│   │   │   └── RentalListing.cs
│   │   ├── Payments/
│   │   │   ├── FinancialActivity.cs
│   │   │   ├── FinancialCommandResult.cs
│   │   │   ├── PaymentAllocation.cs
│   │   │   ├── PaymentSubmission.cs
│   │   │   ├── PaymentTypes.cs
│   │   │   └── Receipt.cs
│   │   ├── PropertyUnits/
│   │   │   ├── Property.cs
│   │   │   └── Unit.cs
│   │   ├── Reports/
│   │   ├── Tenancies/
│   │   │   ├── AgreementAcceptance.cs
│   │   │   ├── Tenancy.cs
│   │   │   ├── TenancyActivity.cs
│   │   │   ├── TenancyAgreement.cs
│   │   │   └── TenancyTypes.cs
│   │   ├── BashaHishab.Domain.csproj
│   │   └── packages.lock.json
│   ├── BashaHishab.Infrastructure/
│   │   ├── AuthenticationDelivery/
│   │   ├── Configuration/
│   │   │   └── SqlServerConfiguration.cs
│   │   ├── Identity/
│   │   │   ├── AccountAdministrationService.cs
│   │   │   ├── AccountAuthenticationService.cs
│   │   │   ├── AccountCookieEvents.cs
│   │   │   ├── AdminBootstrapService.cs
│   │   │   ├── ApplicationClaimsPrincipalFactory.cs
│   │   │   ├── ApplicationSignInManager.cs
│   │   │   ├── ApplicationUser.cs
│   │   │   ├── ApplicationUserValidator.cs
│   │   │   ├── AuthenticatedUserContext.cs
│   │   │   └── IdentityRegistration.cs
│   │   ├── Media/
│   │   ├── Persistence/
│   │   │   ├── Configurations/
│   │   │   │   └── DatabaseSchemaConfiguration.cs
│   │   │   ├── Migrations/
│   │   │   │   ├── 20261004172636_InitialSchema.cs
│   │   │   │   ├── 20261004172636_InitialSchema.Designer.cs
│   │   │   │   └── BashaHishabDbContextModelSnapshot.cs
│   │   │   ├── Queries/
│   │   │   ├── BashaHishabDbContext.cs
│   │   │   ├── BashaHishabDbContextFactory.cs
│   │   │   ├── DraftListingService.cs
│   │   │   ├── ListingImageService.cs
│   │   │   ├── ListingLifecycleService.cs
│   │   │   ├── ListingModerationService.cs
│   │   │   ├── ListingPublicationService.cs
│   │   │   ├── LocalListingImageStorage.cs
│   │   │   ├── PropertyUnitService.cs
│   │   │   ├── PublicListingService.cs
│   │   │   └── SystemOverviewService.cs
│   │   ├── BashaHishab.Infrastructure.csproj
│   │   ├── DependencyInjection.cs
│   │   └── packages.lock.json
│   └── BashaHishab.Web/
│       ├── Contracts/
│       │   ├── Accounts/
│       │   ├── Administration/
│       │   ├── Advances/
│       │   ├── Billing/
│       │   ├── Inquiries/
│       │   ├── Maintenance/
│       │   ├── Marketplace/
│       │   ├── Payments/
│       │   ├── PropertyUnits/
│       │   ├── Reports/
│       │   └── Tenancies/
│       ├── Controllers/
│       │   ├── AccountController.cs
│       │   ├── AdminAccountsController.cs
│       │   ├── AdminListingsController.cs
│       │   ├── AdminOverviewController.cs
│       │   ├── DashboardController.cs
│       │   ├── ErrorController.cs
│       │   ├── HomeController.cs
│       │   ├── ListingImageContentController.cs
│       │   ├── OwnerDraftListingsController.cs
│       │   ├── OwnerListingImagesController.cs
│       │   ├── OwnerListingLifecycleController.cs
│       │   ├── OwnerListingPublicationController.cs
│       │   ├── OwnerPropertiesController.cs
│       │   └── PublicListingsController.cs
│       ├── Properties/
│       │   └── launchSettings.json
│       ├── Security/
│       │   ├── AccountAuthorization.cs
│       │   ├── AdminBootstrapCommand.cs
│       │   ├── ApplicationServiceCollectionExtensions.cs
│       │   └── WebServiceCollectionExtensions.cs
│       ├── ViewModels/
│       │   ├── Accounts/
│       │   │   ├── AccountForms.cs
│       │   │   └── DashboardPage.cs
│       │   ├── Administration/
│       │   │   └── AccountAdministrationForms.cs
│       │   ├── Advances/
│       │   ├── Billing/
│       │   ├── Inquiries/
│       │   ├── Maintenance/
│       │   ├── Marketplace/
│       │   │   ├── DraftListingForms.cs
│       │   │   ├── ListingImageForms.cs
│       │   │   ├── ListingModerationForm.cs
│       │   │   ├── ListingPublicationForm.cs
│       │   │   └── PublicListingBrowse.cs
│       │   ├── Payments/
│       │   ├── PropertyUnits/
│       │   │   └── OwnerPropertyUnitForms.cs
│       │   ├── Reports/
│       │   ├── Tenancies/
│       │   └── ErrorViewModel.cs
│       ├── Views/
│       │   ├── Accounts/
│       │   │   ├── AccessDenied.cshtml
│       │   │   ├── Dashboard.cshtml
│       │   │   ├── ChangePassword.cshtml
│       │   │   ├── Login.cshtml
│       │   │   ├── Register.cshtml
│       │   │   └── Status.cshtml
│       │   ├── Administration/
│       │   │   ├── _AccountHistory.cshtml
│       │   │   ├── AccountDetails.cshtml
│       │   │   ├── AccountHistory.cshtml
│       │   │   ├── Accounts.cshtml
│       │   │   └── SystemOverview.cshtml
│       │   ├── Advances/
│       │   ├── Billing/
│       │   ├── Home/
│       │   │   └── Index.cshtml
│       │   ├── Inquiries/
│       │   ├── Maintenance/
│       │   ├── Marketplace/
│       │   │   ├── _DraftFields.cshtml
│       │   │   ├── _ListingImage.cshtml
│       │   │   ├── AdminListingDetails.cshtml
│       │   │   ├── AdminListingHistory.cshtml
│       │   │   ├── AdminListings.cshtml
│       │   │   ├── CreateDraft.cshtml
│       │   │   ├── DraftDetails.cshtml
│       │   │   ├── Drafts.cshtml
│       │   │   ├── EditDraft.cshtml
│       │   │   ├── ListingLifecycleFailure.cshtml
│       │   │   ├── ListingModerationFailure.cshtml
│       │   │   ├── OwnerImageAlbums.cshtml
│       │   │   ├── OwnerImages.cshtml
│       │   │   ├── OwnerListingLifecycle.cshtml
│       │   │   ├── OwnerListingStates.cshtml
│       │   │   ├── PublicationFailure.cshtml
│       │   │   ├── PublicBrowse.cshtml
│       │   │   └── PublicDetails.cshtml
│       │   ├── Payments/
│       │   ├── PropertyUnits/
│       │   │   ├── CreateProperty.cshtml
│       │   │   ├── CreateUnit.cshtml
│       │   │   ├── Properties.cshtml
│       │   │   └── Units.cshtml
│       │   ├── Reports/
│       │   ├── Shared/
│       │   │   ├── Components/
│       │   │   │   ├── _Imports.razor
│       │   │   │   ├── AccountWelcome.razor
│       │   │   │   ├── BrandLogo.razor
│       │   │   │   ├── EmptyState.razor
│       │   │   │   ├── EverydayDashboard.razor
│       │   │   │   ├── LandlordDashboard.razor
│       │   │   │   ├── TenantDashboard.razor
│       │   │   │   ├── OverviewMetric.razor
│       │   │   │   ├── PlatformFooter.razor
│       │   │   │   ├── PlatformHeader.razor
│       │   │   │   ├── PublicHero.razor
│       │   │   │   ├── RentalCard.razor
│       │   │   │   ├── UiIcon.razor
│       │   │   │   └── WorkspaceNavigation.razor
│       │   │   ├── _Layout.cshtml
│       │   │   └── Error.cshtml
│       │   ├── Tenancies/
│       │   ├── _ViewImports.cshtml
│       │   └── _ViewStart.cshtml
│       ├── wwwroot/
│       │   ├── brand/
│       │   │   └── bashahishab-logo.png
│       │   ├── css/
│       │   │   └── site.css
│       │   ├── js/
│       │   │   ├── features/
│       │   │   ├── services/
│       │   │   │   └── http.js
│       │   │   ├── listing-images.js
│       │   │   └── site.js
│       │   └── lib/
│       │       └── bootstrap/
│       │           ├── css/
│       │           │   └── bootstrap.min.css
│       │           ├── js/
│       │           │   └── bootstrap.bundle.min.js
│       │           ├── LICENSE
│       │           └── vendor.json
│       ├── appsettings.Development.json
│       ├── appsettings.json
│       ├── appsettings.Production.json
│       ├── BashaHishab.Web.csproj
│       ├── packages.lock.json
│       └── Program.cs
├── tests/
│   ├── BashaHishab.EndToEndTests/
│   │   ├── BashaHishab.EndToEndTests.csproj
│   │   ├── packages.lock.json
│   │   └── README.md
│   ├── BashaHishab.IntegrationTests/
│   │   ├── AccountAdministrationIntegrationTests.cs
│   │   ├── AdminBootstrapIntegrationTests.cs
│   │   ├── ApplicationRegistrationTests.cs
│   │   ├── BashaHishab.IntegrationTests.csproj
│   │   ├── DatabaseSchemaTests.cs
│   │   ├── DraftListingIntegrationTests.cs
│   │   ├── ErrorHandlingTests.cs
│   │   ├── FoundationHostTests.cs
│   │   ├── FrontendDesignTests.cs
│   │   ├── IdentityIntegrationTests.cs
│   │   ├── ListingImageIntegrationTests.cs
│   │   ├── ListingLifecycleIntegrationTests.cs
│   │   ├── ListingModerationIntegrationTests.cs
│   │   ├── ListingPublicationIntegrationTests.cs
│   │   ├── OwnerPropertyUnitIntegrationTests.cs
│   │   ├── packages.lock.json
│   │   ├── PersistenceConfigurationTests.cs
│   │   ├── PublicListingIntegrationTests.cs
│   │   ├── SqlServerDatabaseTests.cs
│   │   └── SystemOverviewIntegrationTests.cs
│   ├── BashaHishab.UnitTests/
│   │   ├── AccountAdministrationTests.cs
│   │   ├── AccountIdentityTests.cs
│   │   ├── AdminBootstrapRulesTests.cs
│   │   ├── ApplicationValidationTests.cs
│   │   ├── ArchitectureBoundaryTests.cs
│   │   ├── BashaHishab.UnitTests.csproj
│   │   ├── DraftListingTests.cs
│   │   ├── ListingImageTests.cs
│   │   ├── ListingLifecycleTests.cs
│   │   ├── ListingModerationTests.cs
│   │   ├── ListingPublicationTests.cs
│   │   ├── OwnerPropertyUnitTests.cs
│   │   ├── packages.lock.json
│   │   ├── PublicListingTests.cs
│   │   └── SystemOverviewTests.cs
│   ├── performance/
│   │   └── README.md
│   └── recovery/
│       └── README.md
├── .editorconfig
├── .env.example
├── .gitattributes
├── .gitignore
├── BashaHishab_Database_Design_v1.0.md
├── BashaHishab_PRD_v1.0 (1).md
├── BashaHishab.sln
├── Claude.md
├── CSE 2291_ SOFTWARE DEVELOPMENT II (1).pdf
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
├── NuGet.Config
└── README.md
```

## Public website increment

```text
src/BashaHishab.Web/
├── Controllers/PublicWebsiteController.cs
├── Controllers/HomeController.cs                    Real homepage feed
├── ViewModels/PublicWebsite/
│   ├── PublicPage.cs                                Typed page content
│   └── PublicWebsiteSettings.cs                      Validated public contacts/origin
├── Views/Home/
│   ├── Index.cshtml                                 Homepage
│   └── PublicPage.cshtml                             Information/policy view
├── Views/Shared/Components/
│   ├── PublicInformation.razor                       Static Blazor article
│   ├── PlatformHeader.razor                          Public/mobile navigation
│   └── PlatformFooter.razor                          Core-page footer
└── wwwroot/
    ├── css/public-website.css
    └── images/editorial/home-corner.png
tests/BashaHishab.IntegrationTests/PublicWebsiteTests.cs
docs/public-website.md
```

Existing Marketplace views/layout and foundation/live SQL tests were extended; no database change or additional architectural layer.
