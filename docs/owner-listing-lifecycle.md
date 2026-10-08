# Owner listing pause and close

Implemented 5 October 2026 from PRD F10, rules 11–14 and approved schema sections 6, 18 and 22. Uses the existing Marketplace module, real EF/Identity adapters and unchanged InitialSchema migration. No fake persistence, new states, tenant action, inquiry behavior, financial behavior or Admin lifecycle control was introduced.

## Supported owner commands

| Current state | Command | Resulting state / activity |
| --- | --- | --- |
| Published | Pause | Paused / Paused event |
| Published | Close | Closed / Closed event |
| Paused | Close | Closed / Closed event |

This increment implements those owner management transitions. Draft creation/edit/publication remains separate. The pause/close commands do not act on Draft, Hidden or already Closed listings; repeated pause is also rejected. This is the scope of these command implementations, not a new grant/prohibition of other future workflows. No reopening, resume, reactivation or republishing of Paused/Closed records is inferred from the mere existence of the states. Owner commands cannot override Admin Hidden state.

The current actor must be an Approved, Enabled Landlord with a valid Identity/security-stamp context. Ownership derives from Listing → Unit → Property → Landlord and is checked again in the transaction; browser-supplied owner, status, timestamp or unit fields establish no authority. Tenant/Admin roles do not receive an owner bypass. A foreign or missing target returns the same 404. These listing commands do not implement the unresolved Pending/Closed **tenancy** operation permissions.

The command accepts only ExpectedVersion, the displayed eight-byte SQL RowVersion encoded as base64, plus the route listing ID. Invalid review tokens return 400; stale tokens and unsupported/repeated transitions return 409. Each successful transition creates a new listing_activity with listing ID, actual actor, UTC timestamp, previous state and resulting state/event type. Previous events remain untouched. There is no newly required reason, catch-all audit log or public history page.

Only Status is changed on the listing. PublishedAt and listing content/audiences/availability remain intact. No listing/image is deleted, tenancy changed, inquiry closed, balance settled or warning generated. Existing separately public image URLs retain the approved C11 visibility. No media retention rule is changed.

## Transactions and concurrency

IListingLifecycleService provides bounded owner lists, owner details and explicit PauseAsync/CloseAsync commands. ListingLifecycleRules provides pure transition/review/event rules. Infrastructure.Persistence.ListingLifecycleService implements real SQL-backed orchestration; AddInfrastructure registers it as scoped.

After an initial owner-scoped target lookup, each write opens a Serializable transaction, reads current account state and reloads the authenticated actor/security stamp. It then locks the owned Unit and the corresponding Listing in the same Unit → Listing order used by publication/future Active-tenancy writers. Parameterized UPDLOCK/HOLDLOCK reads obtain fresh authoritative state; RowVersion and transition rules are revalidated after lock acquisition. There is no vacant-unit restriction added to withdrawing an advertisement.

The listing status and new activity are saved and committed together. A rowversion conflict returns 409; transaction disposal rolls back failed/uncommitted writes. Other SQL errors, deadlocks and ambiguous commits use the existing sanitized error handler; no in-memory lock, blind retry or financial idempotency record is introduced. Concurrent commands with the same reviewed token cannot intentionally append two successful transitions: after one commits, the other must review the changed status/version. Actual locking/event rollback remains pending live SQL verification.

## MVC and UI

Consumer: the existing MVC browser. No separate JSON endpoint/application/deployment was added.

| Route | Method / purpose |
| --- | --- |
| /owner/listings | GET paginated owned listings with title, property/unit labels and state. Includes the owner's retained Draft/Published/Paused/Closed/Hidden records. |
| /owner/listings/{listingId}/lifecycle | GET owner management detail and current review token. |
| /owner/listings/{listingId}/pause | POST ExpectedVersion; Published only. |
| /owner/listings/{listingId}/close | POST ExpectedVersion; Published or Paused only. |

Account.Landlord protects all routes; global antiforgery protects POSTs. GET cannot execute commands. Responses are no-store. Lists use existing defaults 1/25, page size 1–100, safe offsets and deterministic Id ordering. The detail's state and review token come from one owner-scoped projection so the UI does not mix different read versions. Owner projections do not expose account credentials, tenant records, inquiry content or internal moderation information.

The account screen and Draft detail link to My listings. Listing detail shows Pause/Close forms only for supported states, links to Draft review where applicable and image management, and displays encoded success/failure messages. Successful writes redirect to the owner's detail; failure shows validation/conflict feedback and a review link. Hidden state has no owner transition button. Lifecycle history is durably stored; no new history-browsing permission/UI was assumed.

## Public visibility and verification

PublicListingService already shares Published + Available + effective Asia/Dhaka date + vacant-unit eligibility between browse and direct details. Paused/Closed never satisfy Published, so subsequent browse/search excludes them and direct detail requests return the existing indistinguishable missing/ineligible 404. This increment preserves that predicate and no-store responses. It does not claim to retract an HTTP response already sent before a later transition.

Offline tests cover all pause/close state pairs, repeated/Hidden/Draft denial, current account roles/status and foreign ownership, stale/malformed tokens, event fields and resulting nonpublic visibility. Database-free integration checks exercise real anonymous route challenges, POST-only semantics, policy/antiforgery, request field allowlists, real service denial before SQL, owner list/detail projections, parameterized Unit/Listing lock translation and the shared Published-only public SQL predicate. Existing offline model/snapshot tests verify no schema drift. There is no substitute database or fabricated persisted transition. Razor is compiled by the Release build; browser end-to-end coverage remains unimplemented.

Pending live SQL/browser acceptance:

1. Successful status/event atomic persistence and unchanged PublishedAt/content/audiences/images; prior history retained.
2. Two pause attempts, two close attempts and competing pause/close requests: one result per reviewed version, no duplicate event; explicit re-review permits Paused → Closed.
3. Concurrent publication/Active-tenancy/media/account changes, actual lock order, stale rowversion rejection, deadlock/constraint/event-save rollback.
4. Owner isolation, forbidden roles/Pending Approval/disabled accounts, antiforgery and overposting through authenticated HTTP requests.
5. Real browse/search disappearance and direct-URL 404 after commit; ordered public images remain governed by C11, not listing lifecycle.
6. Rendered list/detail/actions, pagination, encoded messages and failure feedback against the real database.

No SQL Server connection, migration, installer or environment modification was performed. The six genuine business decisions remain: landlord-created credentials; tenant lookup/privacy; Pending/Closed tenancy operations; unavailable-listing inquiry eligibility; access after role changes; payout warnings. Next implement confirmed Admin listing metadata review/Hide/Restore moderation, with separate authorization and durable moderation history.

Final checks on 5 October 2026 passed: locked restore, structure/configuration, Release build with zero warnings/errors, formatting, JavaScript syntax and 335 tests (222 unit + 113 integration). Two live-SQL cases were skipped; no browser end-to-end suite is claimed.

The subsequent [Admin moderation increment](admin-listing-moderation.md) adds a separately protected review/Hide/Restore service. The owner's existing scoped detail now shows the current approved Hide reason only while Hidden, without granting access to full moderation history or any Admin command. Owner transitions remain unchanged.
