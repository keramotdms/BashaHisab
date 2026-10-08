# Public listing browse, search and details

Homepage entry update (6 October 2026): GET `/` now redirects to the existing anonymous `/listings` page instead of the foundation placeholder. Visitors see the same public listing cards, search controls, paging and empty state. No separate listing query, visibility exception, seeded content or change to availability dates is introduced.

Implemented 5 October 2026 from PRD F11 / public listing rules and layout, approved attribute/filter decisions and schema sections 4–7. Uses the existing Marketplace module and real EF/SQL Server mappings without a schema or migration change. No fake persistence, inquiry/contact, rental application, booking, payment, landlord profile or Admin feature was added.

## Visibility and public data

Anonymous visitors and signed-in users use the same public GET routes. Browse and direct detail queries share a database eligibility predicate: Status = Published, AvailabilityStatus = Available, AvailableFrom present and at/before the current Asia/Dhaka business date, and no Active tenancy for that unit. Draft, Paused, Closed, Hidden, Not Available, missing-date, future-date and occupied records are excluded. Pending tenancy is not Active occupancy. A date arriving does not publish/change state.

TimeProvider supplies UTC; the approved Asia/Dhaka timezone determines the calendar date independently of server local time or request fields. Both queries filter eligibility before projection/return. Ineligible detail IDs and missing IDs return the same 404, including direct URLs. No authenticated owner route is reused as a public read.

Public listing cards project only listing ID for navigation, title, area, city/town, advertised BDT rent, property type, bedroom/bathroom counts, optional size and available-from date. Details add description, approved Address + Area + CityTown, availability, approved audiences and the owner display name explicitly allowed by the PRD. Owner name is plain text; there is no linked profile/contact action. Location comes from Property; unit attributes come from Unit; advertised rent remains independent of default/agreed rent.

No owner/account/tenant/property/unit identifiers, email, phone, credentials, security stamps, account approval/enabled/lockout fields, tenancy details, balances, receipts, internal lifecycle timestamps/versions, moderation reasons or histories are returned in public DTOs. Internal joins still use normal keys to establish the approved relationships; they are not public response fields.

Descriptions and all names/query text are Razor encoded. No HTML-rich description contract, extra public fields, maps/geocoding or contact buttons are introduced. The subsequent [listing-image increment](listing-images.md) adds the first ordered image to cards and ordered images to details. Public image metadata is limited to image ID, caption and display order; no filesystem key is exposed. Missing/broken images retain a neutral fallback.

## Filters and validation

| Query field | Implemented mapping |
| --- | --- |
| Location | Case-insensitive contains on Area OR CityTown only. Address is displayed, not searched. Optional text bound 100. |
| MinPrice / MaxPrice | Optional inclusive lower/upper advertised-rent bounds in BDT. Nonnegative, two-place decimal, DECIMAL(12,2) range; minimum cannot exceed maximum. |
| Bedrooms / Bathrooms | Optional exact positive integer count. No business maximum beyond approved INT storage. |
| PropertyType | Optional case-insensitive contains, text bound 100; no invented type catalog. |
| Audience | Optional one approved category; matching listing has that audience among its multiple selections. Bachelor, Sub-let, Small Family, Large Family only. |
| Page / PageSize | Defaults 1 / 25; size 1–100, positive page and safe INT offset. Deterministic listing Id order. |

Range/exact-count controls and bounds are technical mappings of the approved filter dimensions, not additional search dimensions or property restrictions. Blank text means no filter; nonblank search terms are trimmed for matching only. Stored PropertyType blanks/whitespace remain unchanged. No free-form sorting, address/title/description search, owner filter, size filter or distance search was added.

Malformed numbers, fractional/overflowing integer fields, unknown audiences, overlong text, invalid money ranges or unsafe page sizes/offsets return a 400 validation form. Invalid input has no result object and never claims a successful empty database search. Controller and service validate; the controller delays persistence resolution until the query passes binding/input checks. Unrecognized extra query fields cannot override status, date, occupancy, owner or visibility.

Filters compose parameterized LINQ/EF queries. Search characters are data for string contains; no concatenated raw SQL, client evaluation of filtering/pagination, unbounded load or in-memory search cache is used. Area/CityTown and PropertyType comparisons explicitly use the schema's approved case-insensitive collation. Leading contains may require scans; index usefulness and load must be measured, not assumed.

## Services and MVC

Application.Marketplace contains IPublicListingService, minimal public query/result contracts, query validation/normalization and approved business-date conversion. Infrastructure.Persistence.PublicListingService is a scoped real EF adapter. It requires the actual configured database to execute valid browse/details; it does not depend on an authenticated actor.

Browse runs a filtered count and bounded page projection. Count/page can differ during concurrent writes; no point-in-time count guarantee is invented. Detail facts and audience selections use one correlated collection projection/SQL query under the same eligibility predicate, with no separate unguarded audience lookup. Read projections are nontracking, contain no current mutable entities in the response and do not write activity/history or change status.

Consumer: the existing MVC browser; no JSON API/external consumer or deployment is added.

| Route | Method / result |
| --- | --- |
| /listings | Anonymous GET with the approved query fields; browse/filter form, cards, empty state and pagination retaining filters. Invalid input 400; valid search uses real persistence. |
| /listings/{listingId} | Anonymous GET; eligible public detail or indistinguishable missing/ineligible 404. Nonpositive IDs are rejected before persistence resolution. |

Responses use no-store to avoid application-level stale public visibility caches. GET performs no mutation. Existing sanitized errors handle unavailable SQL/configuration; failure is not replaced with fictional listings. The shared layout links to Browse rentals. Forms reset paging for a new search; Previous/Next preserve the applied filters and page size. UI uses existing Bootstrap/Razor and includes price, exact-count, text and audience controls, listing cards, public facts and encoded multiline description.

## Verification boundaries

Unit tests cover query limits/ranges/precision, optional fields, normalization, approved audience validation, Dhaka midnight date boundary, existing pure visibility rules and an exact public DTO field allowlist. Database-free integration tests exercise actual anonymous invalid-search form responses, direct-ID rejection, AllowAnonymous/GET-only metadata, real service registration and SQL translation of combined filters, pagination and detail audiences. Translated public SELECT projections are checked for absence of account contacts/credentials/internal data. Razor compilation is checked by the Release build.

No fake EF provider, repository, user store or search results were added. SQL translation and pure visibility tests are not executed database search/permission evidence. Live SQL/browser checks remain pending:

1. All listing lifecycle/availability/date/occupancy combinations filter identically for browse and direct details, including Dhaka midnight and direct future/hidden/occupied IDs.
2. Real location/PropertyType case-insensitive contains behavior, literal wildcard/quote search strings, inclusive price bounds, exact counts and audience membership.
3. Pagination/count/joins under realistic volume, no duplicate cards from audience multiplicity, relevant query plans and indexes.
4. Actual SELECT data/HTTP rendering exposes only approved fields, with encoded descriptions/query input; anonymous pages need no login and contact/profile/actions are absent.
5. Visibility/state changes appear on subsequent uncached requests; a read does not mutate publication/availability/occupancy. No guarantee is made that a response already sent remains current after later changes.
6. Responsive filter/card/details UI and future actual-media integration once approved storage is implemented.

No SQL Server was installed, provisioned, contacted or altered; migrations are unchanged/unapplied. Existing real-SQL tests remain skipped without a configured target; browser end-to-end tests remain unimplemented.

Final checks on 5 October 2026 passed: locked restore, structure/configuration, Release build with zero warnings/errors, formatting verification, JavaScript syntax and 182 unit plus 87 integration tests (269 passed total). Two live-SQL tests were skipped. This increment adds 16 unit and ten database-free integration cases. Executed search/collation/visibility and browser acceptance remain pending real SQL.

## Remaining decisions and next feature

Unchanged genuine business gates: landlord-created credentials; tenant lookup/privacy and association eligibility; Pending/Closed operation permissions; unavailable-listing inquiry eligibility; access after role changes; payout warnings. This feature neither decides nor implements affected workflows.

Recommended next feature: owner listing-image upload/replacement/removal/reordering and public image rendering using confirmed formats, byte/count/ordering rules and safe storage. Keep inquiry/contact actions gated. Real SQL acceptance remains necessary for all prepared persisted features.
