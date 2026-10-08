# Owner listing publication

Implemented 5 October 2026 from PRD F10 / rules 11–14 / AC11, approved schema sections 6–7/20/22, and the existing Draft/Identity services. Uses the existing Marketplace module, EF/Identity architecture and InitialSchema migration. No schema or migration change was required. Public discovery/search, tenancy writes, pause/close/restore and unrelated workflows remain separate work.

## Confirmed behavior

An Approved, Enabled Landlord may publish their own Draft. Ownership derives through Listing → Unit → Property → Landlord, not a client owner ID. Admin is not an owner-role bypass. Tenant, anonymous, disabled and Pending Approval accounts cannot publish.

The command requires the current Draft's reviewed eight-byte RowVersion. It loads authoritative saved content and audiences, validates required title/description, positive BDT rent with confirmed precision, known availability, AvailableFrom when Available and one to four distinct approved audiences. It checks current Active-tenancy occupancy and any other Published listing for the same unit. Pending tenancy does not occupy/reserve the unit. Images are optional; publication does not require an upload.

Only Draft → Published is implemented. Repeated publication, stale content/audience review, Hidden, Paused, Closed and other non-Draft states are rejected by this command; this does not define other lifecycle workflows. Successful publication stores the UTC PublishedAt and appends Published listing_activity with listing ID, actor, timestamp and Draft → Published state. Existing creation history is retained. No mandatory publication reason or universal audit event is invented.

Availability and public eligibility are separate from publication status. A future AvailableFrom or Not Available does not prevent an otherwise valid vacant-unit publication; the approved public eligibility projection still requires Published + vacant + Available + effective date. This increment does not implement discovery or make any public route available.

## Concurrency and transaction boundary

Infrastructure.Persistence.ListingPublicationService implements IListingPublicationService and is scoped in AddInfrastructure. The server accepts only the route listing ID and ExpectedVersion; no submitted content, target unit, owner, timestamp, status, occupancy or competing-listing flag can establish authority.

The preliminary owner-scoped lookup identifies the unit outside the transaction and does not establish final eligibility. Inside an explicit Serializable transaction, the adapter:

1. Re-reads the account's current role/approval/enabled state and validates the actual security stamp, discarding request-local tracked identity state.
2. Acquires the owned Unit using parameterized EF FromSqlInterpolated with UPDLOCK, HOLDLOCK.
3. Acquires the listing using the same hints, constrained to that locked Unit; reads fresh storage rather than reusing tracked listing state.
4. Revalidates Draft status and submitted RowVersion, then reads Active-tenancy and other Published-listing predicates plus saved audience rows within the transaction.
5. Validates saved content/eligibility, updates status/PublishedAt and appends the event in one SaveChanges/commit boundary. The rowversion remains EF's additional concurrency guard.

Resource lock order is current-account authorization read → Unit update/held lock → Listing update/held lock → occupancy/Published ranges → audiences → state/event writes. Two publication attempts for the same unit serialize on Unit even when they target different Drafts. After waiting, each re-reads the authoritative state; only one valid attempt can become Published. The existing filtered unique(UnitId) WHERE Status='Published' index is the structural backstop. Its specific duplicate-key failure returns a conflict; unrelated SQL failures are not mislabeled as duplicate publication.

SQL Server's update locks are retained through the transaction, and HOLDLOCK supplies serializable semantics for the hinted reads. See [Microsoft table-hint documentation](https://learn.microsoft.com/en-us/sql/t-sql/queries/hints-transact-sql-table). Offline query tests verify parameterized translation, not actual lock execution or lock granularity. Locks may cover keys/pages more broadly according to the engine; there is no row-only or deadlock-free guarantee.

Future Active-tenancy creation/activation/reopening must use the same Unit anchor before tenancy/listing changes, as required by schema section 22, and close a Published listing atomically. This feature does not implement those workflows. Serializable occupancy predicates additionally protect the vacancy check within publication; arbitrary out-of-band SQL is not an approved writer.

State/history changes roll back together on failed save/commit. EF stale-writer and the specific Published-index violation become 409 conflicts. Deadlocks, other storage errors and ambiguous commit failures use existing sanitized error handling; no blind retry, simulated success, in-memory lock or financial-idempotency record is introduced. Repeating a completed command cannot create another publication event because the target is no longer Draft.

## MVC route and UI

Consumer: the same MVC browser. POST /owner/listings/{listingId}/publish accepts ExpectedVersion and requires Account.Landlord, global antiforgery and no-store responses. GET cannot publish. No separate JSON API/deployment is added.

Draft details show a Publish this Draft form with the displayed review token when currently vacant. An occupied unit shows an explanation; backend checks remain authoritative for direct requests and races. On success, the command redirects to My Draft listings with an encoded publication acknowledgement. The listing disappears from the Draft-only list. No Published-management detail route is implicitly introduced.

Validation failures return 400; stale/non-Draft/occupied/competing publication returns 409 with an encoded failure screen and a link to review current Drafts. Foreign/missing target IDs return the same 404. Anonymous requests challenge to login and unauthorized signed-in accounts use existing access-denied behavior. Failed responses do not contain private owner/unit/tenant data. No lifecycle fields are accepted from the client.

## Verification boundaries

Unit tests cover current actor/ownership, Draft-only transitions/repeated publication, stale/malformed tokens, vacancy and competing listings independently, saved-content/audience requirements, availability/public-visibility separation and publication event contents. Offline integration tests cover real service registration, parameterized Unit/Listing lock-query SQL translation, existing filtered uniqueness metadata, anonymous challenge, POST-only route and owner-policy/antiforgery configuration. No fake persistence or database substitute is used.

Live SQL and authenticated browser verification remain pending:

1. Successful own-Draft publication persists status/UTC PublishedAt and exactly one new Published event, retaining Created history.
2. Owner isolation, guessed IDs, Tenant/Admin/Pending/disabled denial, antiforgery and overposting resistance.
3. Two requests for the same Draft: only one transition/event; the other conflicts after revalidation. Two different Drafts for one unit: exactly one Published listing/event and one unchanged Draft, including requests overlapping in time.
4. Concurrent Draft/audience edit and publication: no stale content is published without valid review; state/event remain consistent.
5. Active occupancy blocks publication; Pending does not. Future Active writers use Unit → Tenancy/listing ordering and atomically close Published state.
6. Event-save/constraint/concurrency failure rolls back publication; no partial state or duplicate history. A losing/rolled-back attempt can be explicitly reviewed and retried safely.
7. Concurrent account disable/security changes, lock contention, actual isolation/index plans, deadlock rollback and authenticated acknowledgement/error screens.

No live SQL connection was opened, migration applied, environment modified or installer run. Existing opt-in SQL tests remain skipped; offline evidence does not prove the matrix above. Browser end-to-end tests remain unimplemented.

Final checks on 5 October 2026 passed: locked restore, structure/configuration, Release build with zero warnings/errors, formatting verification, JavaScript syntax and 166 unit plus 77 integration tests (243 passed total). Two live-SQL tests were skipped. This increment adds 19 unit and four database-free integration cases. Real database concurrency and rollback are still pending verification.

## Remaining decisions and next feature

Unchanged genuine gates: landlord-created credentials; tenant lookup/privacy and association eligibility; Pending/Closed operation permissions; unavailable-listing inquiry eligibility; access after role changes; payout warnings. None is resolved or implemented here.

Recommended next feature: public listing browse/search and details using confirmed public fields, filters and eligibility/Asia-Dhaka effective dates, while keeping inquiry creation/posting outside scope until its affected business decisions are resolved. Real SQL acceptance remains necessary for all prepared persisted features.

The subsequent [public listing increment](public-listings.md) now implements those anonymous read-only pages. Earlier “no discovery” statements describe this document's publication increment; contact/inquiry actions remain absent. Next implement confirmed media handling/public image rendering and verify the prepared features on real SQL.

The subsequent [owner pause/close increment](owner-listing-lifecycle.md) now provides a separate My listings management route and protected Published → Paused, Published/Paused → Closed commands. It preserves publication history/PublishedAt and does not add republishing or reopening. The publication command still accepts only Drafts.
