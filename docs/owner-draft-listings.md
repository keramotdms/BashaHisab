# Owner rental-listing Drafts

Implemented 5 October 2026 from PRD F10, private ownership rules, approved availability/audience decisions and schema sections 6–7/20. This increment uses the existing Marketplace module, Identity actor context, EF mappings and InitialSchema migration. No schema or migration change was required.

## Scope and validation

Approved, Enabled Landlords may create a Draft for their own vacant unit, list their own Drafts, read Draft details and update Draft content. Flat Owner uses the Landlord role. Admin has no ownership bypass. Tenant, Pending Approval, disabled and anonymous accounts cannot use these operations. PRD F10's creation vacancy requirement is enforced against current Active-tenancy occupancy; Pending tenancy does not reserve a unit.

Required content: nonblank Title up to 200 characters, nonblank Description without an invented business length limit, positive AdvertisedRent fitting DECIMAL(12,2) in BDT, a known availability value and one to four distinct approved audiences. More than two money decimal places is rejected without rounding. Audiences map to Bachelor, Sub-let, Small Family and Large Family in the existing child table.

Availability defaults to Available in the new form. AvailableFrom is required when Available, optional when Not Available and retained if supplied in either case. No automatic date default or requirement for a future date is introduced. A future date does not prevent private Draft management and does not publish the listing. Location comes from Property; public attributes come from Unit. Advertised rent is stored independently of DefaultRent and future AgreedRent.

Draft updates preserve the persisted UnitId, Draft status, CreatedAt and null PublishedAt. The request cannot reassign the unit/owner or change lifecycle status. Only Draft content is editable here; other states cannot be converted to Draft. An existing Draft remains privately manageable if occupancy later changes: vacancy is checked at creation under F10, while publishing will require its own vacancy check. No tenancy operation is introduced.

No single-Draft-per-unit restriction exists in the approved schema. This increment does not add one. Saving replaces the desired audience set atomically rather than offering independent child-delete endpoints. Empty audiences are invalid even for Drafts. Images remain optional and upload/media operations are separate work.

## Services, persistence and history

Application.Marketplace contains IDraftListingService, command/query/response contracts, Draft rules and the existing IListingValidationService. Business validation does not simulate persistence. Infrastructure.Persistence.DraftListingService is the real EF adapter; AddInfrastructure registers it as scoped. Every listing query derives ownership through Listing → Unit → Property → Landlord. Unit lookup, details, list/count and command targets are owner-scoped before returning data. Foreign-owner and absent IDs return the same NotFound response. Draft detail queries require Draft status; no private content from other lifecycle states is returned through this increment.

Creation uses a Serializable transaction, re-reads the actor's role/approval/enabled state and security stamp, loads the owned unit/current occupancy and validates content before writing. Listing creation, audience children and the defined Created listing_activity event commit together. The event preserves actor, UTC instant and null → Draft state; an audience/history failure rolls back the listing as well. CreatedAt is supplied from TimeProvider in UTC. The generated ID is returned only after commit.

Updates use a Serializable transaction, fresh actor checks, an owner-scoped listing lookup and the submitted base64 eight-byte RowVersion. Missing/malformed versions are invalid; stale versions and non-Draft edits conflict. The parent is updated even for audience-only changes so SQL rowversion protects the complete Draft. Audience set differences and listing content commit together. EF concurrency exceptions roll back and return a conflict; other storage/deadlock errors use the existing sanitized handler. No blind retries or simulated success occur. Actual locks, concurrent occupancy/account changes, audience integrity and rollback still require SQL verification.

Content edits do not invent an Updated history type or generic audit log; the schema approves listing creation/lifecycle events rather than every title change. No publication/moderation event or public history screen is added. No financial idempotency record is used for this nonfinancial workflow. The owner list is paginated by deterministic Id, with page 1 / size 25 defaults, size 1–100 and safe integer offsets. No additional search/filter/public consumer is introduced.

## MVC contract and screens

Consumer: the existing MVC browser. No separate API server or JSON consumer is required. Routes require Account.Landlord, no-store responses, global antiforgery for POST and Razor output encoding.

| Method / route | Contract |
| --- | --- |
| GET /owner/listings/drafts | Page/PageSize; paginated own Draft list. |
| GET /owner/listings/drafts/create/{unitId} | Owned vacant-unit context and blank Draft form. |
| POST /owner/listings/drafts/create/{unitId} | Form.Title, Description, AdvertisedRent, Availability, AvailableFrom, repeated Audiences. Unit target comes from route; ownership comes from server. |
| GET /owner/listings/drafts/{listingId} | Own Draft detail and current property/unit attributes. |
| GET /owner/listings/drafts/{listingId}/edit | Own Draft content and ExpectedVersion review token. |
| POST /owner/listings/drafts/{listingId}/edit | Same content fields plus Form.ExpectedVersion; no replacement UnitId or status. |

Success redirects to Draft details after commit. Invalid form/query is 400; unavailable creation occupancy or stale/state update is 409; foreign/missing resources are 404. Anonymous requests challenge to login; authenticated unauthorized requests use existing access-denied behavior. Validation-error rendering rechecks ownership before returning unit metadata. On a stale edit, reload current details and edit again; the server never silently replaces the submitted review version to allow an overwrite.

Screens: own Draft list, create form, details and edit form with shared fields, audience checkboxes, availability/date controls and validation summaries. Account status links to My Draft listings; vacant units link to creation. Description is encoded text with preserved line breaks. No publishing/public discovery, inquiries, image operations, pause/close/moderation or deletion is implemented.

## Verification boundaries

### Unit lookup query correction — 6 October 2026

The Create Draft GET failed because `SingleOrDefaultAsync` applied a unit-ID predicate to the constructor-projected `DraftUnit`; EF Core could not translate that expression. The shared lookup now applies the target-ID filter to the owned Unit entity before the display projection. Form loading, Draft creation and Draft detail loading use this same filtered query. Ownership and vacancy rules, bounded server-side retrieval and schema remain unchanged; no client-side evaluation workaround was added.

A SQL-provider regression test reproduces the original translation failure and checks the corrected target/owner query. The separate opt-in `BASHAHISHAB_DRAFT_LOOKUP_VERIFICATION_CONNECTION` test uses existing approved landlord/unit records and real Identity actor resolution to execute the lookup read-only. It creates no accounts/listings, changes no records and requires a designated migrated development database with an owned unit. Authenticated rendered-page acceptance remains a manual check after restarting the development app.

Unit tests exercise actor/owner rules, creation vacancy, event shape, Draft-only editing, malformed/stale review versions, required content, money precision, distinct approved audiences, availability/date conditions, safe pagination and command allowlists. Offline integration tests exercise real DI, owner-query SQL translation without execution, anonymous challenges, route/antiforgery metadata and real MVC binding plus validation of repeated audience/date/amount inputs. Razor compilation belongs to the Release build. No fake provider, repository, user store or persistence result is used.

Live SQL and authenticated browser verification remain pending:

1. Applied migration/catalog, real owner login, isolated Draft lists/details/create/edit for two owners, guessed IDs and overposted fields.
2. Generated identity/rowversion, correct enum-to-stored-value mapping, audience children and exactly one creation event.
3. Audience/history failure rolls back creation; failed content/audience update leaves prior Draft intact.
4. Two stale editors, including audience-only edits, cannot overwrite newer content; concurrent updates cannot leave zero audiences.
5. Concurrent tenancy activation/account disable/security changes cannot bypass transactional creation/authorization checks; lock/deadlock errors roll back.
6. Draft content remains private, descriptions encoded, antiforgery enforced; future dates do not publish anything.
7. SQL plans, query bounds and per-owner counts/pagination under realistic volume.

No SQL Server was provisioned, installed, contacted or changed for this task. The existing opt-in SQL tests remain skipped without an explicit verification connection; the end-to-end project remains empty.

Final checks on 5 October 2026 passed: locked restore, structure/configuration, Release build with zero warnings/errors, formatting verification, JavaScript syntax and 147 unit plus 73 integration tests (220 passed total). Two live-SQL tests were skipped. This increment adds 27 unit and 14 database-free integration cases. Passing offline tests is not evidence of executed SQL constraints, transactions or authenticated browser acceptance.

## Remaining decisions and next feature

Unchanged business gates: landlord-created initial credentials; tenant lookup/privacy and association eligibility; Pending/Closed operation permissions; unavailable-listing inquiry eligibility; access after role changes; payout warnings. No affected workflow was implemented or resolved.

Recommended next feature: owner listing publication with confirmed vacancy, one-Published-per-unit, ownership, lifecycle/history and availability rules, followed by public discovery. Keep unresolved inquiry behaviors gated and verify database-backed functionality on real SQL before acceptance.

The subsequent [publication increment](owner-listing-publication.md) implements that owner-only Draft → Published command. Draft detail now offers a publish form; success removes the record from the Draft-only list and shows an acknowledgement. The earlier “no publishing” statements describe this document's original increment, not the subsequent publication feature. Public discovery and remaining lifecycle/media workflows are still unimplemented.
