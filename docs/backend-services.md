# Backend service contracts and validation

## Rental module implementation — 6 October 2026

The [confirmed rental modules](rental-modules.md) now have scoped EF-backed services, Application request/response contracts, shared actor/resource validation, DI registration and protected MVC screens. BR01–BR06 have been resolved by the user's subsequent answers recorded there. Older statements below about those workflows being unimplemented/gated describe the previous increment. No migrations or fake stores were added. Live LocalDB verification covers production service execution, transaction rollback, concurrent confirmation, real Identity cookies/forms and role-change history.

The subsequent [operator Admin bootstrap](admin-bootstrap.md) adds Application.Accounts request/result contracts, IAdminBootstrapService, pure input/initial-Admin/history rules and the scoped real Identity/EF adapter. It creates an Approved/Enabled Admin through UserManager only after a serialized initial-Admin guard, with atomic bootstrap history. The explicit command uses private password input and existing secret configuration; it exposes no HTTP contract or automatic startup write. Schema unchanged; persisted execution remains unverified without SQL Server.

Date: 5 October 2026. Scope: database-independent preflight validation for confirmed requirements. Existing architecture and persistence mappings are unchanged. This service-layer increment added no authentication, repository, database simulation, business HTTP endpoint, transaction, file upload or notification workflow. The subsequent [Identity integration](authentication.md) supplies current authenticated BusinessActor contexts without changing these validators.

## Implemented boundaries

Domain feature folders contain typed account/status/category values and the internal BusinessActor snapshot. Existing persistence entities still use their documented string fields; the new domain enums do not silently remap stored values or JSON contracts. Explicit persistence/API translation belongs to later adapters.

Application feature folders contain request records, authoritative context records, response records, service interfaces and stateless validation implementations. ValidationResult distinguishes input problems, confirmed business-rule failures, forbidden actor/resource relationships and decision-required gates. A valid result means only that the supplied inputs/context passed preflight checks; it never means a write succeeded.

| Service | Requirements read | Implemented validation |
| --- | --- | --- |
| Property/unit | PRD F02; schema 4–5 | Landlord role, approval/enabled state, owner/property match, required location/labels, approved lengths, label-in-use context, nonnegative default rent, required positive bedroom/bathroom integers, optional positive whole-square-foot size, optional free text PropertyType with blank preservation. PropertyRequest validates creation input, not permission to edit an arbitrary property. |
| Listing | PRD F10–F11; schema 6–7 | Owner/unit match, positive BDT advertised rent, required title/description, approved distinct audiences, conditional AvailableFrom, publication vacancy/uniqueness/Hidden checks. Public eligibility is independently derived from Published + vacant + Available + effective date. |
| Image metadata/order | PRD F10 + approved media amendments; schema 8 | Exact byte maximum, JPEG/PNG decoder-result requirement, four-image count/replacement boundary, captions and blank-to-NULL normalization, exact active-image permutation for ordering. No decoder, filesystem operation, storage or upload endpoint is supplied. |
| Billing | PRD F04; schema 11 | Active-tenancy Landlord validation, monthly uniqueness context, first-day billing month, required due date/rent line, supported item types and amounts. Pure balance response preserves independent payment/due states and rejects over-allocation. No automatic billing/proration/penalty. |
| Payment | PRD F05–F06 + D04–D05; schema 12–14 | Tenant/Landlord submission against one explicit same-tenancy bill for every method; review only for unreviewed claims, no self-review, relevant Landlord review of Tenant submissions, Admin exception for Landlord submissions, mandatory confirmation/rejection text, UUID and current-balance revalidation. Review contracts expose neither replacement bill nor replacement amount. |
| Separate ledgers | PRD F07; schema 15–16 | Landlord-owned Active-tenancy commands, positive amounts, UUID/note validation, required application bill, optional same-tenancy Received/Refunded bill reference, prepaid application limited by both balances, prepaid/deposit refunds limited by their own balance. No deductions, deposit-to-bill application or automatic settlement. |
| Maintenance | PRD F08; schema 17 | Tenant membership/category/description for opening; relevant Landlord and Open→In Progress→Resolved transitions; optional bounded notes, no invented reopening or attachments. |
| Tenancy lifecycle | PRD F03/core rules + D10; schema 9–10 | Landlord Pending activation at/after effective date with vacancy; Landlord-only Pending cancellation; ordinary Active closure with end date; agreed reopening requiring both acceptances, correct parties/context, unapplied agreement and occupancy recheck. Future cancelled tenancy targets Pending. Responses indicate proposed state only; no history or financial records are changed. |

Money validation uses decimal, two-place precision and the documented DECIMAL(12,2) bound for individual stored amounts. Inputs are rejected without silently rounding/truncating. Aggregate balance inputs do not inherit an invented per-record maximum. Existing maximums and category sets are respected; no extra search, payment or legal rules were introduced.

## Trust and composition

BusinessActor and all Context/Agreement records are internal authoritative data, not client-editable request models. Future Identity/persistence adapters must derive them from authenticated/current records and check existence before invoking validators. Browser-supplied owner IDs, roles, approval flags, occupancy, duplicate flags, balances or agreement acceptances must never establish authority. Image size/format must ultimately come from the actual upload and real decoding; metadata validation alone is not content verification.

Web is the existing composition root. AddApplicationValidation initially registered eight scoped interfaces/implementations; the subsequent [Admin increment](admin-accounts.md) adds the ninth account-administration validator. Application/Domain retain no MVC, EF, Identity or DI package dependency. Pure validators resolve without SQL/authentication registrations. Real Identity/Admin write adapters are registered separately and require storage for execution; no fake success/store is provided.

The business-date parameter is an authoritative Asia/Dhaka calendar date supplied by a future time adapter, not a request-controlled override. Public availability date comparisons do not schedule publication or mutate availability.

## Gates

Pending/Closed billing, claims/review, ledger writes and maintenance return a BR03 decision-required result. This deliberately does not choose whether those actions will eventually be allowed. The explicitly confirmed lifecycle cancellation/reopening operations are separately validated.

BR01 landlord-created initial credentials, BR02 global tenant lookup/association eligibility, BR04 Open inquiry posting across unavailable states, BR05 historical access after role changes, and BR06 payout warnings remain unimplemented. No inquiry posting, role-change/history-access service, onboarding, cross-owner financial disclosure or payout-warning behavior is inferred.

Reopening validation specifically returns a BR05 decision-required result if an old participant now holds the opposite role. It does not infer permanent loss of historical rights or continued access from the old FK.

SQL Server still blocks live migration verification and database-backed execution: authoritative context loading, uniqueness race handling, aggregate locking/concurrency, persistent idempotency, atomically creating allocations/receipts/history, historical snapshots and real constraint tests. Pure validators cannot guarantee these transactional properties; every state-sensitive check must run again inside the future transaction.

At this original validation increment, authentication, media decoding/storage, MVC/API binding, actual history generation, collections queries and due-date agreement application remained later implementation work. The subsequent increments below implement selected integrations; collections queries and due-date agreement application remain future work. No simulated persistence is provided.

## Verification and next step

Final verification on 5 October 2026: locked restore passed; structure/configuration checks, Release build (zero warnings/errors), formatting and JavaScript syntax passed. Tests: 52 unit and 20 integration passed; two live-SQL integration tests skipped. The end-to-end project remains empty. PowerShell scripts parsed successfully; no SQL setup or verification script was executed.

Unit tests cover input boundaries, actor approval/status, ownership, publication/discovery dates, target-bill integrity, reviewer permissions, balance independence, separate ledgers, lifecycle agreements and explicit unresolved gates. DI integration tests resolve all services without database/authentication. Existing offline migration tests continue to check that the model matches its snapshot; live SQL tests remain skipped.

The subsequent [Identity/authenticated-actor increment](authentication.md), [Admin account workflows](admin-accounts.md) and [owner property/unit creation/listing](owner-properties-units.md) now prepare those integrations. Next implement confirmed rental-listing Draft creation/management, then publication/discovery. Keep unresolved workflows gated, and verify database-backed execution against real SQL before acceptance.

[Owner Draft listing management](owner-draft-listings.md) now adds real EF-backed create/update/list/detail services using the existing Marketplace validator, current actor, parent ownership, creation history and RowVersion checks. These services require SQL for persisted execution; offline tests do not simulate persistence. Next implement confirmed owner publication, followed by discovery; the six business gates remain unchanged.

[Owner listing publication](owner-listing-publication.md) now adds the real EF publication adapter with persisted-content validation, explicit SQL Unit → Listing serialization, RowVersion and filtered unique-index protection and atomic publication history. It accepts only a review token and route target. Live SQL concurrency/rollback evidence is pending; next implement confirmed public discovery while keeping the six business gates unchanged.

[Public listing queries](public-listings.md) now add a real EF anonymous browse/detail adapter with shared visibility, Asia/Dhaka business dates, approved filters, bounded pagination and minimal public DTOs. Query validation is database-free; actual search/data requires SQL. No contact/inquiry or other unresolved workflow is implemented. Next implement confirmed listing media operations/public image rendering.

[Listing images](listing-images.md) now adds IListingImageService, owner/public image contracts, real SQL metadata operations and local validated file storage. Existing ImageValidationService enforces metadata/ordering rules; actual uploaded bytes are bounded and decoded by ImageSharp before storage. Owned listing locks serialize all metadata writers; recovery rechecks SQL references under the same lock. MVC commands use the current actor, global antiforgery and minimal public image IDs. No schema change or fake persistence was added. Live SQL/permission/concurrency/file-recovery acceptance remains pending.

[Owner listing lifecycle](owner-listing-lifecycle.md) adds IListingLifecycleService, pure actor/state/review/event rules and the real EF pause/close adapter. Owner-scoped private list/detail projections support the required forms; serialized commands append activity and update state atomically. No generic status update, reactivation, tenant/Admin write or unresolved workflow was introduced. Live state/event/concurrency and browser verification is pending; no schema change was required.

[Admin listing moderation](admin-listing-moderation.md) adds IListingModerationService, pure permission/review/state/provenance/event rules, real EF metadata/history projections and reasoned Hide/Restore with Unit → Listing serialization. State and moderation event commit atomically; owners receive only their current Hide reason and Admins receive listing-scoped history. No account-management mutation, generic listing edit, publication override or fake persistence was added. SQL-backed concurrency/rollback/privacy/browser acceptance is pending; schema unchanged.

[Admin system overview](admin-system-overview.md) adds ISystemOverviewService, count-only contracts/SystemOverviewRules and a scoped real EF aggregate adapter. The specific SystemCounts permission is enforced before five sequential server-side count queries; no entities, private fields, cached/fabricated counts or write commands are returned. Real SQL/browser count acceptance remains pending; no schema change was required.
