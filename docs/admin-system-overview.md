# Read-only Admin system overview

Implemented 5 October 2026 from PRD F09/sections 3 and 6, approved schema administration/count requirements and the existing Identity, property/unit and listing modules. No schema/migration change, stored statistics entity, fake persistence, new status or business action was introduced.

## Exact counts

| Area | Counts displayed | Existing source |
| --- | --- | --- |
| Accounts | Total; Admin, Landlord, Tenant; Pending Approval, Approved; Enabled, Disabled | AspNetUsers, PrimaryRole, ApprovalStatus, IsEnabled |
| Properties | Total | properties |
| Units | Total | units |
| Listings | Total; Draft, Published, Paused, Closed, Hidden | rental_listings.Status |
| Listing images | Total existing image records | listing_images |

Role, approval and enabled status are independent breakdowns of the same account total, not additive populations. Enabled includes enabled Pending Approval accounts; it is not a substitute for approval or an authentication-lockout measure. Counts use the current saved fields across all existing records, including demo records if actually present. No distinct Owner/Tenant/Profile table or fictional acceptance population is counted.

Published is a saved listing state, not a count of publicly eligible advertisements. A Published record may be future-dated, Not Available or otherwise fail the existing public eligibility query. No computed occupancy, visible-listing, unique-owner, conversion, growth, time-series, performance or financial metric is introduced. Properties/units count records independently; a unit is not a property. Image counts use active metadata rows, not filesystem scans, storage-size totals or retained media history.

This increment limits record totals to existing implemented account/property/unit/listing/media areas. It does not expose tenant details, contacts, credentials, inquiry content, balances, payments, bills, deposit/prepaid totals, maintenance data, generic audit counts or speculative future feature metrics.

## Authorization, contracts and queries

Only a currently Approved, Enabled Admin authorized by **Admin.SystemCounts** may access the overview. The controller's existing policy and SystemOverviewRules enforce that specific permission. Owner/Tenant, anonymous, Pending Approval, disabled and invalid-role accounts are denied. IAuthenticatedUserContext uses the established real Identity/security-stamp mechanism; no claim-only shortcut or fake Admin identity is introduced.

Application.Administration contains ISystemOverviewService, numeric AccountCounts/ListingCounts/AdminSystemOverview response contracts, the result classification and pure authorization rules. Infrastructure.Persistence.SystemOverviewService is a scoped real EF adapter registered by AddInfrastructure. There is no client-supplied actor, scope, owner, date, state or filter parameter.

The service issues five sequential server-side reads on the existing scoped DbContext:

1. One conditional COUNT_BIG aggregate for all account dimensions, using canonical admin/landlord/tenant role values, PendingApproval/Approved and independent IsEnabled predicates.
2. Property COUNT_BIG.
3. Unit COUNT_BIG.
4. One conditional COUNT_BIG aggregate for the existing five listing states and total.
5. Listing-image COUNT_BIG.

Queries do not load individual accounts/listings or join child tables that could multiply counts. Result fields are 64-bit integer counts. Successful empty grouped queries map to actual zero totals; unavailable SQL, configuration or query errors are not caught and replaced with empty statistics. Existing sanitized error handling reports failures. No database write, SaveChanges, stored count, history event, cache or filesystem operation is performed.

Each account/listing breakdown and its total share a single aggregate query. Reads across entity types are independent current reads and can reflect concurrent changes between queries. No extra lock transaction, cross-table snapshot guarantee, formal analytics/reporting accuracy promise or background statistics job is inferred. Actual query plans/performance at production volume remain verification work.

## MVC and frontend

**GET /admin/overview** is the only action; Admin.SystemCounts and no-store responses are required. POST has no route. The consumer remains the existing MVC browser; no JSON/external API consumer or separate deployment was added.

The existing Administration view folder contains SystemOverview.cshtml with total summary cards and accessible count tables. The view explains separate account dimensions and Published-versus-public eligibility. Approved Admin account-status navigation links to the overview. The overview has no forms or create/edit/delete/approve/disable/hide/restore/lifecycle controls, chart, export, notification or financial summary. Individual records are not linked or exposed on the page.

## Verification and live boundaries

Unit tests cover approved/enabled Admin permission, forbidden roles/states and invalid/anonymous actors, exact numeric response field allowlists, existing listing-state vocabulary and a read-only service contract. Database-free integration checks exercise the real anonymous challenge, POST rejection, SystemCounts policy/no-store metadata, actual service registration/actorless denial before SQL and SQL translation of server aggregates without private account/content projections. Change-tracker checks confirm these offline operations do not introduce tracked records. Existing model/snapshot checks remain unchanged. No fake provider/store or simulated successful database read is introduced; Razor compilation is covered by build.

Pending real SQL/authenticated-browser acceptance:

1. Correct totals and independent dimensions for mixed roles/approval/enabled states, all five listing states, real empty tables and actual persisted property/unit/image records.
2. Admin-only access after approval/disable/security-stamp changes; owner/tenant denial and no data exposure on forbidden/error responses.
3. Queries return only counts, perform no database mutation/history creation and do not double count child relationships.
4. Real count query plans/volume behavior and the documented independent-read semantics during concurrent changes.
5. Rendered cards/tables, zero-count display, no mutation controls, no-store and sanitized unavailable-database feedback.

No SQL Server was installed/provisioned/contacted or environment changed, and no migration was created/applied. The end-to-end test project remains empty. The six business gates remain unchanged: landlord-created credentials, tenant lookup/privacy, Pending/Closed tenancy permissions, unavailable-listing inquiry eligibility, access after role changes and payout warnings.

Recommended next implementation: the already-approved operator-run initial Admin bootstrap and separate local acceptance/demo fixture initializer, using real Identity and configuration-supplied secrets/phones. This would prepare accounts for later SQL-backed acceptance without deciding the gated Landlord-created credential workflow. SQL installation/provisioning remains outside the current authorization; fixture execution requires an approved configured database.

Final checks on 5 October 2026 passed: locked restore, structure/configuration, Release build with zero warnings/errors, formatting and JavaScript syntax. Tests: 256 unit + 125 integration passed (381 total), with two live-SQL cases skipped. This increment adds seven unit and four database-free integration cases. No real SQL aggregate result or browser end-to-end verification is claimed.
