# HTTP/API structure

## Subsequent rental MVC contracts

See [rental module routes and permission boundaries](../rental-modules.md#browser-contracts) for the now-implemented same-browser commands/queries. No separate JSON consumer, API service or generic financial CRUD was added. These commands validate antiforgery, account state, current role/resource access, lifecycle, concurrency and persistent financial idempotency where applicable. Older route sections below document prior increments.

Controllers, Contracts, ViewModels and Security belong to BashaHishab.Web. MVC forms/queries are sufficient; no separate API application/server or duplicate persistence layer. Home/Index is a foundation shell. The infrastructure error action /error/{statusCode} returns sanitized HTML or ProblemDetails for JSON consumers, preserving the HTTP status and trace reference. This creates no business JSON API contract.

The shared browser requestJson helper sends same-origin credentials and antiforgery tokens for state-changing requests, encodes JSON bodies and exposes HTTP errors. It makes no request by itself; approved endpoint contracts must be defined before wiring product calls. MVC form antiforgery validation is registered globally.

For each later JSON endpoint record approved consumer, query/command purpose, method/route, auth/approval/permission, input/output DTOs, validation, errors/status, filtering/paging/sort and concurrency/idempotency. Version/OpenAPI only for approved JSON needs. No endpoints/consumers are added solely because Proposal mentions Swagger/Postman.

Never generic CRUD for financial/lifecycle transitions. Resolve the current schema gates before affected contracts. Payment/financial correction endpoints remain unimplemented; the subsequent confirmed account MVC routes are documented below.

# Confirmed account MVC routes

See [Identity MVC contracts](../authentication.md#mvc-contract) for login/logout, role-specific self-registration, account status and current-password change. Consumer: the same MVC browser. All writes require antiforgery; private account screens use Account.SignedIn, and protected business endpoints must use approval/resource validation. No JSON authentication API or external consumer is introduced. Existing sanitized error handling applies; storage-dependent actions cannot succeed offline.

## Admin account MVC routes

See [Admin account contracts](../admin-accounts.md#mvc-contract-and-screens) for protected account listing/detail/history and explicit POST approval/enable/disable commands. All routes require Admin.AccountAdministration; all writes require antiforgery and a review concurrency stamp. No JSON API, generic account update, role-change, delete or impersonation endpoint is introduced. Live persistence verification is pending.

## Owner property/unit MVC routes

See [owner property/unit contracts](../owner-properties-units.md#mvc-consumer-and-routes) for /owner/properties lists/create forms and owned parent unit lists/create forms. Consumer: the same browser, Account.Landlord policy, antiforgery on writes. Ownership is derived/checked in services before data is returned; foreign parent IDs return no data. These are private record lists, not rental advertisements. No JSON API, edit/delete/transfer/publish endpoint is introduced. Live persistence verification is pending.

## Owner Draft listing MVC contracts

The browser uses six owner-scoped routes for Draft list/create/details/edit, with two POST commands and global antiforgery. See [contracts, fields and outcomes](../owner-draft-listings.md#mvc-contract-and-screens). No publishing route or new JSON consumer is introduced.

## Owner publication MVC command

POST /owner/listings/{listingId}/publish accepts ExpectedVersion only and requires the current Approved/Enabled owning Landlord, antiforgery, saved-content/eligibility checks and transactional serialization. GET cannot publish. See [publication contract and outcomes](../owner-listing-publication.md#mvc-route-and-ui). No public discovery or JSON consumer is added.

## Public listing MVC queries

GET /listings and GET /listings/{listingId} allow anonymous access and use shared Published/vacant/Available/effective-date eligibility. Browse accepts only approved location/price/room/type/audience filters and bounded paging. See [public contracts/privacy/validation](../public-listings.md#services-and-mvc). No JSON consumer, write or contact/inquiry action is introduced.

## Listing-image MVC contracts

The owner browser uses paginated /owner/listing-images and /owner/listings/{listingId}/images, with multipart upload/replace and antiforgery-protected remove/reorder POST commands. Account.Landlord and real ownership checks apply; an image ID cannot establish ownership. GET /listing-images/{imageId} is anonymous public image content, returning JPEG/PNG bytes or 404. See [image routes, limits, responses and storage boundaries](../listing-images.md#mvc-routes-and-screens). No JSON/external consumer or separate API application is added.

## Owner listing pause/close MVC contracts

GET /owner/listings and /owner/listings/{listingId}/lifecycle expose owner-scoped state management. POST /owner/listings/{listingId}/pause and /close accept ExpectedVersion only with owner policy/antiforgery. Pause supports Published → Paused; Close supports Published/Paused → Closed. Unsupported/stale transitions return 409, malformed versions 400 and missing/foreign records 404. See [lifecycle contract and transaction boundary](../owner-listing-lifecycle.md). No reactivation, generic status-edit JSON API or external consumer is introduced.

## Admin listing review/moderation MVC contracts

GET /admin/listings, /admin/listings/{listingId} and /admin/listings/{listingId}/history require Admin.ListingModeration for read-only metadata and target-specific history. POST /hide and /restore below the target accept ExpectedVersion + mandatory Reason ≤500, with global antiforgery. Published/Paused → Hidden; Hidden → Paused requires matching latest Hide provenance. See [routes, contracts and atomic moderation](../admin-listing-moderation.md). No JSON consumer, owner/tenant access, Closed reopening or publication bypass is added.

## Admin system overview MVC query

GET /admin/overview requires Admin.SystemCounts and returns only current account/property/unit/listing/image counts in a no-store MVC screen. No request parameters, POST/write controls, JSON/external consumer, individual account fields or financial totals are introduced. See [exact counts and query boundaries](../admin-system-overview.md).
