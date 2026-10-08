# Frontend design

## Normalization frontend increment — 8 October 2026

The first frontend increment follows the [confirmed normalization decisions](decisions/normalization-product-decisions.md) without enabling unimplemented backend workflows.

- Shared static Blazor navigation uses `WorkspacePresentation` for permission-filtered groups, segment-aware workspace routes and one active link. Owner groups: Portfolio, Rentals, Money, Requests and Account. Tenant groups: Home, Find a home, My rental, Messages & requests and Account. Admin groups: Overview, Operations and Account.
- Shared private routes (tenancies, bills, payments, ledgers, agreements, maintenance, inquiries and payout warnings) now retain the workspace shell. Public discovery and login remain outside it. This is presentation metadata, not an authorization change.
- Tenant home prioritizes rental balances/history, repairs and inquiries. A missing summary is explicitly unavailable rather than a fabricated zero balance. Owner naming is consistent in header/workspace while the stored Landlord role remains unchanged.
- Admin overview offers existing account, listing, narrow payment-review and payout-warning destinations. Record counts remain labeled as totals, not invented pending-queue sizes.
- Account settings explain that capability requests and identity submissions are not yet available. There are no fake verification badges, new role grants, workspace-switch permissions, NID forms or notification records.
- A dedicated workspace stylesheet supplies grouped navigation, mobile menu layouts, summary spacing, horizontally scrollable tables and semantic active-link/breadcrumb indicators.

Verification: structure/configuration, Release build (zero warnings/errors), formatter and JavaScript syntax passed. 286 unit and 208 integration tests passed; 16 opt-in SQL tests skipped. New tests cover shared private-route shell selection, public/anonymous/disabled boundaries, one active navigation link for nested drafts and unavailable rental balances. The end-to-end project has no tests. Browser preview returned connection refused at localhost:7143; authenticated desktop/mobile visual acceptance remains pending. No schema, persistence or authentication policy changed.

The supplied logo now defines the visual identity. The premium direction uses evergreen, restrained lime and warm neutral surfaces, compact metric bands, editorial public headings, plain task/record rows and grouped forms. Read the [red-team review and delivery plan](premium-ui-review.md) for the critique, design tokens and quality gate.

## Daily dashboard and account access

The business modules and planned PRD scope are mapped in [Dashboard modules by role](dashboard-modules.md). Landlord and Tenant render separate dashboard components; Admin retains its independent system overview. Shared account utilities are separate from each role's business modules.

`/dashboard` is separate from `/account/status` (account settings). Login defaults to the dashboard while preserving validated local return URLs. Approved Admins reach the existing system overview with account/listing review shortcuts. Approved Landlords see actual owner-scoped property, Draft and listing totals plus up to five property and Draft shortcuts from existing services. Reads run sequentially because they share a scoped EF context. Pending accounts receive the approval notice without querying protected owner records. Tenants receive the existing rental discovery/account actions; unimplemented tenancy/financial screens do not display invented figures.

The header exposes Login and both Tenant/Landlord registration paths to visitors. Authenticated users have a Dashboard link and a native, keyboard-accessible account menu containing settings, password change and POST sign-out with an antiforgery token. Existing server-side endpoint permissions remain authoritative.

The supplied UI/UX document guides task-oriented navigation and separation of account settings from daily operations. Its examples of financial, maintenance, document and property-manager functionality do not create new implemented workflows or roles.

Self-service account deletion is new scope. Its confirmed review/blocker rules and proposed schema addition are recorded separately in [Account deletion scope](account-deletion-scope.md). The settings policy panel explicitly states that submission is not yet available; no deletion action, request persistence or migration has been introduced.

The frontend uses server-rendered Blazor components inside the existing ASP.NET Core MVC application. The public header, workspace navigation, rental cards, public hero, account welcome panel, summary metrics, empty states and footer are reusable `.razor` components in `Views/Shared/Components`. MVC embeds them using the static Component Tag Helper. No separate application, interactive circuit or browser-side Blazor runtime is required.

MVC controllers, routes, request models, form submissions, antiforgery and validation remain authoritative. Components receive display projections and the authenticated business actor; they do not query the database or implement business workflows. Navigation uses the existing `AccountPermissions` rules. Endpoint authorization remains enforced independently.

The design uses teal accents, light backgrounds, responsive rental cards, consistent forms/tables and role-specific workspace navigation. Public browse includes the existing search form and pagination. Listing details retain the approved public fields and image fallbacks. Login and registration use a shared welcome panel. Admin overview presents only existing record counts. Owner and Admin forms use the shared workspace styling.

Local CSS provides mobile layouts, keyboard focus, a skip link and reduced-motion support. Local Bootstrap remains available for existing form/grid utilities. Images continue through the existing public media endpoint. No external fonts, stock photographs, CDN or fabricated listings/statistics were introduced.

Frontend rendering tests cover anonymous account pages without SQL, permission-based navigation and encoded rental labels with missing-image rendering. Existing service/controller tests continue to check business behavior. Browser acceptance should include mobile width, keyboard navigation, real uploaded images and validation errors.

Future screens should reuse these components after their workflows are approved. The unresolved credential, privacy, tenancy permission, inquiry eligibility, role-change access and payout-warning decisions remain outside this design implementation.

Framework reference: [Blazor components in MVC](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/integration?view=aspnetcore-10.0).

Verification: Release build passed with zero warnings/errors; formatting, structure and JavaScript checks passed. The test suite passed 414 tests with four opt-in live-SQL tests skipped. Dashboard access, role-specific rendering, visitor login/registration navigation, the supplied logo asset and token-protected sign-out rendering are included. Branded login and public search were visually checked on a temporary loopback development preview without submitting credentials or application writes; public search had no horizontal overflow at a 390 px viewport. Authenticated workspace browser acceptance remains pending. Normal HTTPS configuration and certificate validation were not modified.

## Public website extension

The true homepage and static information/policy pages follow the existing logo/palette and static Blazor/MVC architecture. Public navigation, mobile Menu, footer, local editorial imagery and SEO metadata are documented in [public-website.md](public-website.md). The editorial image is never used as rental evidence.
