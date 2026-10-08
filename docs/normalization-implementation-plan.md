# Normalization implementation baseline

Date: 8 October 2026.

Product authority: [Final Product Decisions for Normalization](decisions/normalization-product-decisions.md), preserved verbatim from the user's attachment. Technical background: [7 October repository review](platform-normalization-review.md).

This document reconciles the decisions with the current implementation and sets phase acceptance gates. Recording decisions does not itself modify the application, apply migrations, approve existing accounts, verify identities, reserve units or publish listings.

## 1. Decisions incorporated

| Area | Confirmed target | What changes from the existing implementation |
| --- | --- | --- |
| Account | One canonical identity, multiple approved capabilities; additional capability requests reviewed by authorized Admin | Replace single-role assumptions across actor, policies, queries and UI. Do not automatically add another capability. |
| Tenant access | Basic account/contact verification supports Tenant activation; unapproved capabilities cannot perform protected actions | Keep account, contact and capability decisions separate. Registration alone is not verified contact. |
| Owner access | Owner approval and identity verification required before public listing | Publication checks must consume real approved verification state. |
| Staff | Explicit permissions controlled exclusively by Super Admin; no unrestricted Staff role | Introduce permission grants with attribution and revocation. No automatic promotion of existing Admins to Super Admin. |
| Removal | Block full removal while the specified active, confirmed-future, financial or contractual/property obligations exist; suspension remains possible | Replace the old undifferentiated role-replacement blocker with capability-specific decisions. |
| Historical access | Former participants retain their own permitted historical records after capability removal | Supersedes the prior rule that removed roles alone lose historical read access. Historical entitlement never grants new writes or unrelated-party access. |
| Separation of duties | Canonical UserId prevents self-tenancy, self-inquiry, self-payment/NID/listing approval and other two-party self-dealing | Dual-capability and Staff contexts must not bypass identity-based checks. |
| Duplicate people | Reviewed canonicalization, compatible relationship migration, duplicate disablement and audit | No automatic merge/delete of identities, money or tenancy history. |
| Contact verification | Phone is the main MVP method; verified contact required for inquiries, authenticated marketplace interactions and sensitive account actions | Real OTP delivery/verification integration is required; never mark legacy phone numbers verified merely because they are populated. |
| Identity evidence | Manual Tenant NID review by a legitimately related Owner or authorized Admin; status belongs to the User and is reusable | Add private evidence, contextual access and access history; later Owners normally receive only verification status. |
| Ownership evidence | Manual ownership/authorization review is in MVP, distinct from Owner identity verification | No government-verification claim; evidence policy remains configurable. |
| Inventory | Property → Floor → Unit; Holding Number, house photos, address, floor count and total unit count on Property | Add Floor and Property media; do not repurpose ListingImage or invent a second four-image limit. Holding Number is not globally unique. |
| Physical attributes | Type-dependent room validation; structured shared/unit amenities and room descriptions | Universal minimum one bedroom/bathroom is superseded. Existing free-text property types cannot silently become restrictive unit-type codes. |
| Search | Minimum bedroom/bathroom counts, Available By date, size/floor/furnishing/parking/amenities and property/unit type | Replace exact room counts consistently in public queries, labels and saved searches. Retain existing audience filtering unless explicitly retired. |
| Offer slot | One current offer lifecycle per Unit, including Draft, review, Published, Paused and Hidden | Existing Published-only uniqueness is insufficient. Available/ComingSoon are availability dimensions within the same slot, not additional offers. |
| Moderation | First listing under new Property and specified identity/authorization/risk changes require review; Restore → Paused | Ordinary updates need not automatically reopen full review. Existing future offers are not auto-published. |
| Contract | Both parties confirm; Pending/Proposed are nonexclusive; Confirmed future tenancy reserves its interval | Owner-only activation is superseded. Historical overlap remains readable; new Confirmed/Active reservations cannot overlap. |
| Notice | Standard acknowledgement differs from mutual early termination; post-acknowledgement withdrawal/change requires both parties | Do not turn acknowledgement into discretionary rejection of a valid notice or infer legal validity. Preserve original notice history. |
| End and handover | EndDate is last scheduled occupied day; normal next availability is EndDate + 1 + turnaround days; default turnaround zero | Scheduled dates do not prove physical vacancy. Actual completion requires handover confirmation. |
| Renewal | Both parties agree; cannot conflict with a Confirmed future tenancy | Confirmation and renewal must serialize against the same Unit reservation aggregate. Nonexclusive interest cannot block renewal. |
| Coming Soon | Occupied units may have a trusted future offer, details, inquiries, saved listing and viewing discussions | Supersedes blanket future-date/Active-occupancy exclusion. No standalone viewing calendar. |
| Notifications | Immediate transactional/in-app matching; email transactional/digests; SMS limited to OTP/security | New domain with actual delivery configuration, logical-event deduplication and separate read/delivery state. |
| Saved content | Saved listings and searches are in MVP; no NID gate for bookmarks | Preferences control relevant marketplace notifications; availability must be on/before requested date. |
| Reports/risk | Listing reports and limited manually reviewed internal flags are in MVP | Add moderation records and queues; no AI scoring or formal dispute system. |
| Finance | Preserve payment IDs, bill links, receipt identity, actors and histories; one payment targets one bill | No multi-bill allocation, arbitrary balance editing or advanced corrections in this work. |

## 2. Target structure and state separation

Retain the current ASP.NET Core/EF Core/SQL Server modular monolith and MVC/static Blazor composition. No new database engine, service deployment or parallel credential system.

```text
Identity User
├── Contact verification
├── Capability requests / assignments / suspension history
├── Controlled administrative permissions
├── Identity verification submissions / private evidence / access history
└── Historical participant entitlements

Owner → Property → Floor → Unit
          ├── Property photos and shared attributes
          └── Ownership/authorization review
                            Unit → current/historical Listing offers
Tenant + Owner + Unit → Tenancy proposals and confirmations
                     → effective terms / notice / renewal / handover
                     → occupancy and future reservations
                     → Bills / Payments / Receipts / separate ledgers

Committed domain events → saved-search matching → recipient notifications
Listing → saved listings / reports / participant inquiries
```

Keep publication lifecycle, moderation visibility and computed availability separate. A Hidden or Paused offer retains the slot even if expected availability changes. Closing/archiving a lifecycle releases the slot without deleting it. Restoring Hidden does not publish it.

Represent both-party acceptance against a particular proposal/terms version. Editing accepted terms must not reuse earlier acceptance. Requested/Pending Review and Approved/Active may be mapped to request status and effective assignment status instead of duplicating every display step as a User state.

Use separate expected reservation intervals and actual occupancy facts. Confirmed future reservations cannot overlap each other or the agreed occupied interval of another tenancy. A current occupant who has not handed over still prevents physical activation of the next tenancy, even if its scheduled start has arrived. A missed handover must not silently cancel the next reservation or fabricate departure.

EndDate retains date-only Asia/Dhaka semantics. Availability uses the later applicable occupancy/turnaround/offer constraint; future confirmed reservations also affect eligibility. No arbitrary owner date can override a trusted occupancy constraint. Ending, Handover Due and ComingSoon may be derived phase labels where that avoids competing state fields.

Historical access after removal must be evaluated separately from operational capability. Retain participant identity/relationship evidence; do not grant general Owner/Tenant powers to make old records readable. Global account disablement remains a security boundary unless explicitly changed.

## 3. Phase plan and dependencies

Follow the user's phase order for development, with explicit release dependencies. Building a phase is not permission to enable a workflow whose verification or delivery dependency does not yet exist.

| Phase | Implementation boundary | Completion evidence |
| --- | --- | --- |
| 1 — Identity, capabilities, permissions | Membership/request/history models; explicit administrative permissions; effective actor; removal/suspension and historical-read authorization; update all single-role consumers | Existing users receive only mapped existing authority. Dual-capability resource checks, no self-dealing, revocation/session behavior and historical reads tested. |
| 2 — Property/Floor/Unit | Add Floor, stable codes, property details/photos, approved unit-type fields and guided inventory forms | Existing IDs retained. Missing legacy floors/details are flagged for completion, not invented. Creating another Unit does not duplicate Property. |
| 3 — Listing lifecycle/slot | Separate moderation/publication; current-offer ownership; property review and version checks | Concurrent Draft/publication cannot create two current lifecycles. Duplicate legacy offers reconciled without deletion. Restore remains Paused. |
| 4 — Bilateral tenancy/reservations | Versioned proposals/acceptance, confirmation, reservation constraints and activation | Unconfirmed proposals remain nonexclusive. Concurrent confirmations have one compatible outcome. New confirmation cannot bypass Tenant NID verification. |
| 5 — Notice/handover/availability | Acknowledgement and mutual agreement, withdrawal rules, turnaround, physical handover and renewal | Date arrival alone never ends physical occupancy. Renewal cannot overlap a Confirmed future tenancy. |
| 6 — Coming Soon/marketplace | Shared availability query, new filters and inquiry eligibility | Coming Soon has trusted evidence; old future-dated rows stay hidden until explicitly eligible; direct URLs agree with browse. |
| 7 — Saved searches/notifications | Bookmarks, saved criteria, preferences, outbox, deduplication, delivery abstraction, superseded notification presentation | Available By and minimum-room semantics match search. Repeated jobs do not duplicate recipients; renewal invalidates stale matching. |
| 8 — Manual verification | Private NID and ownership evidence, contextual access, manual review, configurable retention and audit | Owner cannot inspect arbitrary users; no self-review; status reuse without sharing files; secure deletion preserves permitted history. |
| 9 — Admin operations | Permission-scoped queues, listing reports, manual risk/support notes and review navigation | Queue access cannot expand domain permission; no formal dispute or automated risk-scoring engine. |
| 10 — Historical cleanup | Remove compatibility columns only after full cutover/reconciliation; update current schema/operating docs | Restore rehearsal, historical access, immutable receipts, finance totals, IDs and FK integrity verified. |

**Verification dependency:** Phase 1 must define real eligibility contracts, and Phase 8 supplies their evidence workflow. New public Owner publication and confirmed Tenant contracts must remain gated until that workflow works, or the necessary verification slice must be developed earlier. Never stub verification as successful, auto-verify existing users, or weaken a gate because Phase 8 is scheduled later.

**Notification dependency:** introduce the transactional outbox before enabling event producers that require durable communication. Receipt/allocation creation stays synchronous inside the financial confirmation transaction; notifications happen after commit.

**Provider dependency:** phone verification needs an approved/configured SMS delivery mechanism; existing configurable email invitation delivery remains relevant. No OTP/setup tokens in logs, browser responses or landlord screens as a delivery substitute. A missing provider must not fabricate successful verification or delivery.

## 4. Migration and recovery controls

1. Inventory the actual database before generating each migration: user roles, verification flags, active relationships, existing offers and financial references. Existing verification reports are not a fresh preflight.
2. Use additive migrations. Preserve InitialSchema and existing PKs. No reset/reseed of the development database as a shortcut.
3. Backfill capability assignments only from known existing roles. Do not derive Super Admin, extra capabilities or NID/contact approval from old account approval.
4. New floors, property photos, holding numbers and type classifications need genuine data. Legacy units retain identity while incomplete inventory is reconciled. Do not extract authoritative floor numbers from arbitrary labels.
5. Before enforcing the broader current-offer slot, produce a duplicate report. Choose a canonical offer under review, archive superseded ones with history, and hold unresolved cases. Do not select winners solely by latest ID or delete losers.
6. Existing Pending/Active tenancies cannot be labeled bilaterally confirmed merely because an owner created them. Preserve recorded occupancy/history and record legacy provenance separately from newly collected acceptances. Do not allow an unreviewed legacy mapping to invent reserved date ranges.
7. Preserve Hidden/Closed transition actors, dates and reasons. Future offers do not become public simply because a new eligibility column exists.
8. Serialize reservation confirmation, renewal, activation and offer transitions around consistent authoritative Unit/tenancy rows. Re-read intervals and versions in the transaction. A standalone application overlap query is insufficient under concurrency.
9. Keep historical financial identities, receipt snapshots and successful-command idempotency intact. Compare pre/post counts, allocation links and ledger totals; never recalculate old receipt presentation from current names.
10. Rehearse migrations against a restored real SQL database. Define application compatibility per phase; old single-role binaries must not run against newly enabled multi-capability semantics. Backups and tested recovery precede destructive cleanup.

## 5. Remaining operational and policy gates

The earlier broad clarification list is resolved by the supplied decisions. The following narrower items are not technical field questions and must not be silently inferred during rollout. They do not block recording the decisions or preparing additive contracts.

- **Super Admin commissioning:** no canonical existing user was designated. An existing Admin must not gain the new staff-management power by automatic migration. An explicit operator-controlled designation is required before enabling those commands.
- **Legacy account and contract rollout:** choose the completion/grandfathering process for existing unverified Owners, Tenants and owner-created tenancies. Preserve current history and do not retroactively fabricate contact verification or bilateral acceptance.
- **Approval wording:** additional capability requests are explicitly Admin-reviewed; Tenant activation after basic/contact verification must not be interpreted as bypassing that review. Whether initial Tenant registration still requires the old account approval needs to be explicit before changing registration behavior.
- **Verification access/retention:** select operational retention periods, acceptable ownership evidence, and rules for expiry/revocation/challenge. The Owner NID access relationship is required; permission to browse/download arbitrary evidence is never implied. The source leaves ownership evidence mandatory-versus-optional tied to publication policy, while first-Property review itself is mandatory.
- **Unit-type rule matrix:** studio zero bedrooms and shared-bathroom room support are confirmed; exact supported types and remaining type-specific minimums must be defined before applying stricter type validation. Do not reintroduce universal one-bedroom/one-bathroom rules.
- **Handover authority and overdue handover:** identify who confirms physical handover and the permitted resolution when a current occupant blocks an upcoming confirmed tenancy. EndDate being the last occupied day must be reconciled with whether Handover Due begins on that day or after it; actual vacancy always requires confirmation.
- **Notice and obligation policy:** contractual permission for standard notice must come from recorded terms/explicit workflow, not invented statutory rules. Define how unresolved contractual/property obligations are represented for capability removal; broad labels cannot be replaced by an arbitrary blocker list.
- **Communication operations:** select providers and deployment configuration, notification retention and which transactional events warrant email/security SMS. Marketplace email offers Instant/Daily Digest/Off; the source recommends Daily Digest rather than mandating a deployment consent policy.

Where the source says “may,” “recommended,” or “configurable,” preserve that distinction. Engineering may choose safe mechanics, but not impose undisclosed legal rules, external providers, new permissions or automatic identity/financial merges.

## 6. Verification checklist for every implementation phase

- Run repository structure/configuration, formatting, build and applicable unit/integration checks.
- Test authorization using canonical user identity, resource membership and effective grants, including multiple capabilities, Staff self-review and removed-capability historical reads.
- Run real SQL tests for migrations, uniqueness, interval races, transaction rollback and financial invariants; do not claim in-memory tests prove SQL behavior.
- Test scoped DTOs and private evidence routes for data leakage; verify read access audits do not contain raw NID or secrets.
- Exercise existing routes and mobile/desktop workspace navigation; migration is not complete while earlier functionality has disappeared without a verified replacement.
- Report exactly which phase is implemented, any live tests not run, remaining configuration gates and recovery limits.

## Current delivery status

Final product decisions recorded and the review reconciled. No normalization phase has been represented as implemented by this documentation update. No application source, schema, migration, account privileges or live data changed.
