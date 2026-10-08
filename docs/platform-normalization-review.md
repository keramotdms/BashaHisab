# BashaHishab platform normalization review

Date: 7 October 2026. Status: **PROPOSAL — repository audit and refactoring plan, not an approved replacement schema.**

**Decision update — 8 October 2026:** the user supplied [Final Product Decisions for Normalization](decisions/normalization-product-decisions.md). Those decisions supersede conflicting recommendations and the clarification questions below. The current [implementation plan](normalization-implementation-plan.md) incorporates Floor entities, confirmed date-range reservations, bilateral confirmation/handover, manual verification, the broader offer slot and retained historical access. This review remains the dated pre-decision audit, not the current decision register.

No application code, existing requirements, database or migrations are changed by this review. The new brief supplies the target direction; its example statuses, queues and workflows are not automatically approved business rules. Existing behavior remains the baseline until an explicit replacement is approved.

## A. Current architecture and problems

### Evidence and inspection boundary

Reviewed the existing PRD, schema/design and architecture documentation, rental-module amendments, authentication, listing, administration and frontend documentation, plus Domain entities, EF configuration/migration, Identity registration/actor mapping, MVC controllers/layout, and persistence services. This is a repository assessment, not a fresh live-database inspection or browser acceptance test. Existing database verification reports remain historical evidence, not proof that a current deployment matches every repository file.

Key implementation evidence:

| Evidence | Finding |
| --- | --- |
| `src/BashaHishab.Infrastructure/Persistence/BashaHishabDbContext.cs` | One shared `IdentityUserContext<ApplicationUser>` and EF database; no independent database per role. |
| `src/BashaHishab.Infrastructure/Identity/ApplicationUser.cs`, `IdentityRegistration.cs`, `AuthenticatedUserContext.cs` | ASP.NET Identity credentials/cookies; one `PrimaryRole`; current approval/enabled/security-stamp checks. No Identity role store is registered. |
| `src/BashaHishab.Application/Accounts/AccountPermissions.cs` | Policies already exist, but evaluate a single role. |
| `src/BashaHishab.Domain/PropertyUnits`, `Marketplace`, `Tenancies` | Property, Unit, RentalListing and Tenancy are already separate. Tenancy references Unit directly, not a required Listing. |
| `src/BashaHishab.Infrastructure/Persistence/Configurations/DatabaseSchemaConfiguration.cs` | Unique property/unit label; one Published listing per Unit; one Active tenancy per Unit; payment/receipt uniqueness; actor/operation/idempotency-key uniqueness. |
| `src/BashaHishab.Infrastructure/Persistence/PublicListingService.cs` | Public eligibility requires Published, Available, date reached, and no Active tenancy. Card and detail queries share eligibility. |
| `src/BashaHishab.Infrastructure/Persistence/TenancyService.cs` | Pending/Active/Closed lifecycle; activation closes Published listings. No notice or renewal workflow. |
| `src/BashaHishab.Infrastructure/Persistence/ListingPublicationService.cs`, `ListingModerationService.cs` | Unit/listing locking, version validation, transactional history. Moderation shares the listing status field. |
| `src/BashaHishab.Application/Administration/ListingModerationContracts.cs` | Hide: Published/Paused → Hidden. Restore: Hidden → Paused, with matching Hide history and reason. Restore never republishes. |
| `src/BashaHishab.Infrastructure/Persistence/TenancyScope.cs`, `InquiryService.cs` | Resource scoping branches on the actor's single Tenant/Landlord role. |
| `src/BashaHishab.Infrastructure/Persistence/FinancialCommands.cs`, `LedgerService.cs` | Persistent successful-command deduplication and ledger-based financial records; these must be retained. |
| `src/BashaHishab.Web/Controllers`, `Views/Shared/_Layout.cshtml` | MVC commands and Razor views with static Blazor composition. Workspace layout is selected by URL prefixes, not page responsibility. |
| `docs/rental-modules.md` | Later decisions resolve the old six workflow gates and restrict Closed writes to refunds. |
| `src/BashaHishab.Infrastructure/Persistence/Migrations/20261004172636_InitialSchema.cs` | Existing initial migration; do not replace it or recreate the populated database. |

### What is already normalized and should remain

- One Identity account store; visitors are not stored as a role.
- Shared physical Property/Unit inventory used by marketplace and rental management.
- Tenancy-based occupancy; no need to invent a manual Unit occupancy field.
- Separate Bills/BillItems, PaymentSubmissions/Allocations, Receipts, prepaid and deposit entries.
- Historical receipt snapshots, lifecycle events, financial audit and optimistic concurrency.
- Owner/participant scoping, protected form commands, SQL Server aggregate locking, immutable financial history.
- Existing inquiry history survives listing visibility changes. Pending/Closed rental permissions already have explicit rules.

### Gaps and conflicting sources of truth

| Area | Current behavior | Consequence for the target |
| --- | --- | --- |
| Account capabilities | `PrimaryRole` and `BusinessActor.Role` are singular; role changes replace the role. | An owner who also rents cannot use both capabilities. Authorization, lookup, reports and UI must change together. |
| Verification | Registration, account approval and Identity contact flags exist; no independent NID verification domain. | Account approval must not be relabeled “identity verified.” Sensitive evidence needs new private storage and review controls. |
| Listing state | Hidden shares the same field as Draft/Published/Paused/Closed. | Moderation obscures publication state; separate dimensions while preserving Restore-to-Paused behavior. |
| Availability | Listing availability/date plus a query excluding all Active tenancies. | Cannot represent a publicly visible future offer during an ending tenancy. Multiple consumers need one availability policy. |
| Tenancy lifecycle | Pending/Active/Closed; creation/activation closes Published offers. | No accepted notice, renewal, scheduled end or future-availability history. A new offer for an occupied unit conflicts with current vacant-only Draft/publication rules. |
| Offer uniqueness | Filtered uniqueness applies only to Published listings. | “One active offer” needs an explicit interpretation for Paused, Hidden and any future review state. |
| Physical attributes | Shared location is already on Property; basic physical attributes are on Unit. | Floor, stable inventory code, shared amenities and furnishing/search extensions are absent. |
| Events | Business history is persisted; no durable event dispatch/matching/notification pipeline. | Audit rows are not notification delivery and must not be used as an implicit message queue. |
| Module boundaries | Layering exists, but persistence services share entities and cross-domain queries. | Introduce responsibility boundaries within existing projects, without splitting databases or deployments. |
| Navigation | Dashboard selects a single role; layout recognizes `/owner`, `/admin` and selected account paths. | Routes such as `/tenancies`, `/bills` and `/inquiries` do not automatically receive the workspace shell. Multi-capability navigation needs explicit page/workspace metadata. |
| Documentation | README and older documents contain historical “unimplemented”/“unresolved” statements contradicted by later module amendments and code. | Create a current behavior inventory and decision supersession record before implementation; do not migrate using stale prose. |

`Unit.DefaultRent`, `RentalListing.AdvertisedRent` and `Tenancy.AgreedRent` are not automatically a normalization defect: they represent a suggested default, an offer and an agreed contract amount. Do not synchronize them after contract creation. Receipt label snapshots are also intentional historical duplication.

## B. Proposed normalized architecture

Retain ASP.NET Core, MVC/Razor/static Blazor, EF Core, SQL Server and the current four projects. Use domain-oriented folders and interfaces inside those projects. A shared database and DbContext are appropriate for atomic rental and financial operations. No PostgreSQL conversion, new API deployment or microservices are needed.

```text
BashaHishab modular monolith
├── Web: public marketplace + capability-aware private workspace
├── Application: commands, queries, permissions, workflow orchestration
├── Domain
│   ├── Identity / access
│   ├── Verification
│   ├── Properties / units
│   ├── Marketplace / saved searches
│   ├── Tenancies / availability
│   ├── Billing
│   ├── Payments / receipts
│   ├── Deposit / prepaid
│   ├── Inquiries
│   ├── Maintenance
│   ├── Notifications
│   └── Administration / audit
└── Infrastructure: Identity, EF/SQL, private/public storage, outbox worker
```

One owner module manages inventory; one tenancy module manages occupancy; the marketplace consumes their approved projections. Admin, Owner and Tenant screens invoke those same domain services under different permissions.

**Access mapping proposal:** keep Identity for authentication and add one authoritative `UserRoleAssignment` model with a small role-definition catalogue. This normalized equivalent avoids adding an unused Identity role store beside custom assignments. Do not maintain both custom memberships and `AspNetUserRoles` as competing authorities. If standard Identity roles are selected instead during implementation review, use them as the sole membership source and explicitly model approval/revocation semantics around them.

Keep account approval/enabled state separate from role-grant approval. A display preference such as “Owner workspace” changes navigation, never grants authority. Owner is the user-facing label for the existing Landlord capability. Staff is not an alias for unrestricted Admin.

## C. Current model → target mapping

| Current model | Proposed target | Treatment |
| --- | --- | --- |
| ApplicationUser / Identity tables | Same user ID and credential store | Retain passwords, claims infrastructure, contact identifiers and account state. |
| User.PrimaryRole | UserRoleAssignment + role catalogue | Backfill one assignment per existing user; then cut over all authorization. Retire column only after compatibility period. |
| AccountLifecycleEvent / role-change operation | Account history plus role-grant/revocation history | Preserve old events; adding a capability is distinct from replacing/removing one. |
| Property | Property, optional shared-amenity relationships | Retain owner/location; add approved shared building attributes. |
| Unit | Unit with stable code and approved physical attributes | Retain identity, PropertyId, label, size/rooms. DefaultRent remains a default until explicitly retired. |
| RentalListing | Rental offer with publication state, moderation state and requested availability constraint | Retain ID/content/rent/photos; derive effective availability from tenancy facts. |
| ListingAudience / ListingImage | Same entities | Retain multi-selection and current file/ordering rules. |
| Listing.AvailabilityStatus / AvailableFrom | Owner offer intent plus derived effective availability | Do not blindly copy advertised dates into tenancy end dates or represent physical vacancy as a manual flag. |
| Tenancy | Tenancy plus effective terms, notice and renewal records | Preserve UnitId/TenantId and history; optional OriginListingId for future traceability. |
| Closed tenancy | Ended or Cancelled only where evidence supports classification | PendingCancelled history identifies cancellation; ambiguous legacy rows require review, not guessed classification. |
| Bill / BillItem | Same | Keep due-date agreements, independent payment/overdue dimensions and immutable financial history. |
| PaymentSubmission / Allocation / Receipt | Same workflow, clearer module boundary | Preserve one target bill and one allocation per confirmed submission. Multi-bill allocation is future scope. |
| DepositLedgerEntry / PrepaidLedgerEntry | Same separate ledgers | Derive balances; retain Closed-refund exception and audit. |
| TenancyAgreement / AgreementAcceptance | Retain bill due-date agreement; extend by explicit agreement purpose only if approved | A rent/renewal agreement must not accidentally execute bill due-date logic. |
| Inquiry / Message / Activity | Same shared participant domain | Adapt role checks to effective capabilities; preserve existing-thread eligibility rules. |
| MaintenanceRequest / Update | Same | Retain Active-tenancy restrictions and event history. |
| FinancialCommandResult | Same | Financial idempotency stays separate from event delivery deduplication. |
| Missing verification/matching/notifications | New isolated entities below | Incremental additions, no fabricated legacy evidence or notifications. |

No empty TenantProfile/OwnerProfile tables are required just to indicate capabilities. Add a profile only when distinct approved fields exist.

Private verification implementation should encrypt sensitive NID values with keys managed separately from the database, keep documents outside public media storage, and authorize every evidence read. Use short-lived access only where supported by the selected storage implementation; never publish permanent evidence URLs. Audit document access without logging the document or NID number. If identity deduplication is approved, design a protected matching mechanism separately; a plain hash of a predictable identifier is not adequate protection. File validation, upload limits and isolated processing are technical safeguards, not evidence that a document or human identity has been verified.

## D. Proposed entities and relationships

Existing PKs remain stable. New transactional records use explicit FKs, UTC timestamps, required actor attribution and concurrency protection where mutable. Date-only rental rules continue using Asia/Dhaka business dates. These are proposed mappings, not a migration specification.

| Domain | Entities and principal fields/relationships | Integrity / ownership |
| --- | --- | --- |
| Identity/access | User; RoleDefinition(Code); UserRoleAssignment(UserId, RoleCode, Status, approval/grant metadata, version); RoleAssignmentEvent | Unique user/role membership; grant/revoke history retained. Global disablement blocks all effective capabilities. No Guest row. |
| Identity verification | VerificationSubmission(UserId, status, submitted/reviewed times, reviewer, rejection reason); VerificationDocument(SubmissionId, side/type, private storage key); VerificationEvent | Separate submissions preserve review history. Required evidence and review permissions follow the approved verification workflow. Protected NID value belongs here, not the public user profile. |
| Ownership verification, conditional | OwnershipVerification(PropertyId, applicant, status, evidence references, reviewer/history) | Add only when ownership verification is made a required workflow. Not inferred from contact verification. |
| Inventory | Property(OwnerUserId, shared location/details); Unit(PropertyId, UnitCode, label, floor, physical attributes); optional amenity catalogue and property/unit associations | Unique stable UnitCode; keep unique label within property. Shared amenities have one authoritative location; any unit override needs explicit semantics. |
| Marketplace | RentalListing(UnitId, offer content/rent, publication status, moderation status, requested available date); audiences/images; listing/moderation history | Many historical offers per Unit; at most one conflicting active offer under the selected policy. Deposit/advance offer terms do not create ledger receipts. |
| Rental relationship | Tenancy(UnitId, TenantUserId, optional OriginListingId, lifecycle/version); TenancyTerms(TenancyId, effective interval, agreed rent and billing terms, agreement reference); Notice(TenancyId, dates, status, actors); Renewal(TenancyId, proposed terms, agreement/status) | Unit remains the required relationship even for off-market tenancies. Terms are versioned/effective-dated; no overwriting previously billed agreement history. |
| Availability | Authoritative query/projection from Tenancy + effective terms/notice + offer constraints | Start without a writable availability table. A future cache is a rebuildable projection with version provenance, never another source of truth. |
| Billing/payment | Bill → BillItem; PaymentSubmission → target Bill; PaymentAllocation → PaymentSubmission + Bill; Receipt → PaymentSubmission | Existing positive amounts, tenancy consistency, outstanding-balance guards and one confirmed receipt remain. |
| Advances | DepositLedgerEntry → Tenancy; PrepaidLedgerEntry → Tenancy and optional Bill under existing rules | Separate nonnegative aggregates; append-only events. No generic balance-edit endpoint. |
| Requests | Inquiry → Listing + tenant participant; Message → Inquiry + actor; MaintenanceRequest → Tenancy; MaintenanceUpdate → request | Visibility follows effective capabilities and resource participation. No private inbox for Admin by default. |
| Matching | SavedSearch(UserId, enabled, structured filters, version); SearchMatch(SavedSearchId, ListingId, availability revision) | User-owned preferences; deduplicate match per meaningful availability revision. Reuse marketplace filter semantics. |
| Notifications | Notification(RecipientId, event reference, kind, safe content/reference, created/read time); optional DeliveryAttempt(NotificationId, channel, status, attempted time) | Read state is independent from delivery and inquiry views. External delivery is conditional on approved channel/provider. |
| Reliable events | OutboxEvent(EventId, aggregate identity/version, type, occurred time, minimal payload, processing metadata); ConsumerReceipt(EventId, consumer) | Persist event with domain commit. At-least-once processing with unique consumer identity; separate from FinancialCommandResult. |
| Administration/audit | Existing domain history; new verification/assignment history | Queues query authoritative domain records; avoid duplicate “queue status” copies. Admin is a policy-controlled actor, not the owner of all domain data. |

### Conceptual normalized ERD

The diagrams distinguish current retained structures from proposed additions through the mapping above. Optional future features are not prerequisites for current functionality.

```mermaid
erDiagram
    USER ||--o{ ROLE_ASSIGNMENT : holds
    ROLE_DEFINITION ||--o{ ROLE_ASSIGNMENT : defines
    USER ||--o{ VERIFICATION_SUBMISSION : submits
    VERIFICATION_SUBMISSION ||--o{ VERIFICATION_DOCUMENT : contains
    USER ||--o{ PROPERTY : owns
    PROPERTY ||--o{ UNIT : contains
    UNIT ||--o{ LISTING : offered_through
    LISTING ||--o{ LISTING_IMAGE : displays
    LISTING ||--o{ LISTING_AUDIENCE : targets
    UNIT ||--o{ TENANCY : occupied_through
    USER ||--o{ TENANCY : rents
    LISTING o|--o{ TENANCY : optional_origin
    TENANCY ||--|{ TENANCY_TERMS : records
    TENANCY ||--o{ NOTICE : receives
    TENANCY ||--o{ RENEWAL : negotiates
    TENANCY ||--o{ MAINTENANCE_REQUEST : has
    LISTING ||--o{ INQUIRY : receives
    USER ||--o{ INQUIRY : initiates
    INQUIRY ||--o{ MESSAGE : contains
```

```mermaid
erDiagram
    TENANCY ||--o{ BILL : owes
    BILL ||--|{ BILL_ITEM : itemizes
    BILL ||--o{ PAYMENT_SUBMISSION : targeted_by
    PAYMENT_SUBMISSION ||--o| PAYMENT_ALLOCATION : confirms_as
    BILL ||--o{ PAYMENT_ALLOCATION : receives
    PAYMENT_SUBMISSION ||--o| RECEIPT : issues_on_confirmation
    TENANCY ||--o{ DEPOSIT_ENTRY : records
    TENANCY ||--o{ PREPAID_ENTRY : records
    USER ||--o{ SAVED_SEARCH : owns
    SAVED_SEARCH ||--o{ SEARCH_MATCH : matches
    LISTING ||--o{ SEARCH_MATCH : qualifies
    USER ||--o{ NOTIFICATION : receives
    OUTBOX_EVENT ||--o{ NOTIFICATION : triggers
    OUTBOX_EVENT ||--o{ CONSUMER_RECEIPT : processed_by
    NOTIFICATION ||--o{ DELIVERY_ATTEMPT : optionally_delivered
```

The optional receipt/allocation cardinality reflects unconfirmed submissions. A **Confirmed** submission still requires exactly one of each, guaranteed by the confirmation transaction plus unique constraints.

## E. Business rules and invariants

1. One account may possess multiple approved capabilities. Unique email/phone prevent identifier duplicates but do not prove one human has only one account. Never automatically merge users, money or histories based on a name or matching document alone.
2. Effective permission = enabled/approved account + effective capability + explicit operation permission + resource relationship + allowed business state. A workspace selector is not an authorization input.
3. Additional capabilities must not grant private access to unrelated tenants, rentals or properties. Existing masked tenant lookup and restricted Admin financial review remain.
4. Check self-review by user identity, not just role. Switching workspace cannot allow someone to approve their own payment.
5. Property is physical shared inventory; Unit is the rentable asset; Listing is an offer; Tenancy is the rental relationship. Keep these FKs stable across successive tenants and offers.
6. Active occupancy is derived from tenancy. A landlord's requested offer date cannot make an occupied unit physically vacant.
7. Planned availability and actual vacancy are different facts. A confirmed future end can yield Coming Soon under the approved policy; renewal must recompute that result.
8. Availability changes never automatically unhide, restore, publish or reopen an offer. Preserve editorial and moderation controls.
9. Publication, moderation and availability are independently evaluated for public cards, detail URLs, images, new inquiries and matching. Existing Open inquiry history/replies retain their separately approved rules.
10. Revalidate unit/tenancy/offer versions inside serialized commands. A notice, renewal, activation and publication racing for one unit must not commit contradictory outcomes. Retain a consistent lock order across affected writers.
11. Preserve max-one current occupancy and active-offer database protection. Historical date overlap remains allowed; do not add a blanket date-range exclusion.
12. Payment confirmation, allocation, receipt, history and idempotency result remain one transaction. An event worker must never be responsible for eventually creating a financially required receipt.
13. Preserve nonnegative bill outstanding/prepaid/deposit aggregates, immutable receipts, actor/reason rules, no self-review, and successful-command deduplication. Closure/notice/renewal do not settle or forgive balances.
14. Until explicitly superseded, Pending/Closed operations remain restricted; Closed refunds are the only Closed write exception. No deductions, corrections, proration or penalties are introduced by this refactoring.
15. NID documents and protected values never appear in public media routes, DTOs, routine logs, saved-search payloads or notification bodies. Verification access requires its own policy and audit.
16. Marketplace notifications reference public rental facts, never the departing tenant. Recheck eligibility and event revision before dispatching a delayed message.

## F. Lifecycle and state models

The following is a **recommended model for approval**, not permission to add every example status from the brief.

| Dimension | Current | Proposed minimal treatment |
| --- | --- | --- |
| Account | Pending Approval / Approved; enabled flag | Retain global account dimensions; do not substitute NID state. |
| Role grant | One PrimaryRole | Pending / Approved / Revoked membership, with history; exact granting authority is a product decision. |
| Contact verification | Identity email/phone flags | Keep independent flags. “Contact verified” is a display result of the selected contact policy. |
| Identity review | Absent | No submission = Unverified; Pending / Verified / Rejected submissions. Resubmission preserves previous attempts. |
| Tenancy | Pending / Active / Closed | Recommend Pending / Active / Ended / Cancelled; notice and renewal as separate records. No persisted Renewed occupancy state. |
| Tenancy phase | Absent | NoticeGiven/Ending may be derived labels on an Active tenancy, avoiding several equivalent occupancy states. Contract Draft is conditional on a real draft workflow. |
| Notice/renewal | Absent | Proposed submitted/accepted/withdrawn/rejected or expired workflow; legal/business authority and effective-date rules must be settled before transitions are implemented. |
| Listing publication | Draft / Published / Paused / Closed / Hidden | Draft / Published / Paused / Closed, plus independent moderation visibility. PendingReview/Rejected only if prepublication review is approved. |
| Moderation | Hidden in publication field | Visible / Hidden plus reasoned events. Preserve current Restore result: Paused and visible, never automatically Published. |
| Effective availability | Manual Available/NotAvailable plus date and Active exclusion | Derived Unavailable / AvailableNow / ComingSoon display result. These are not publication states. |
| Payment | Pending/confirmed/rejected workflow | Preserve existing states and transaction rules. No “eventually confirmed” financial state introduced. |
| Inquiry | Open / Closed | Preserve existing transitions and historical access. New/reopen eligibility for ComingSoon requires a decision. |
| Maintenance | Open / In Progress / Resolved | Retain existing lifecycle and Active-tenancy permissions. |

Suggested tenancy flow:

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: approved activation + start reached + vacancy
    Pending --> Cancelled: authorized cancellation
    Active --> Active: accepted notice changes planned end
    Active --> Active: accepted renewal creates effective terms
    Active --> Ended: approved completion rule
```

Notice does not end current occupancy. Renewal supersedes the relevant future end only under agreed effective terms. Reaching a date and confirming actual departure must not be conflated without a specific automatic-completion rule. Existing historical Closed records retain their original events regardless of new display terminology.

For Hidden migration, reconstruct the prior publication state from the approved Hide event where reliable, retain Hidden visibility, and implement Restore as an explicit transition to Paused. Missing or inconsistent history is an exception to resolve; do not guess that Hidden means Published.

## G. Domain events and reliable processing

Use internal typed events, an SQL-backed transactional outbox and a modest hosted worker. No broker is necessary. Critical invariants remain synchronous; events communicate already-committed facts.

| Event | Producer | Consumer / effect |
| --- | --- | --- |
| CapabilityGranted / Revoked | Access | Session invalidation, audit; navigation reflects effective grants. |
| VerificationSubmitted / Reviewed | Verification | Authorized review queue and, if specified, recipient notification. |
| TenancyActivated / NoticeAccepted / RenewalAccepted / TenancyEnded | Tenancies | Recompute authoritative availability; record event with aggregate version. |
| UnitAvailabilityChanged | Availability | Marketplace projection refresh and saved-search matching; no automatic publication. |
| SavedSearchMatched | Matching | Create a deduplicated recipient notification with public content. |
| PaymentSubmitted | Payments | Existing authorized review queue; notification only under defined recipient rules. |
| PaymentConfirmed | Payments | Notify after allocation/receipt already committed; do not move financial creation to a worker. |
| MaintenanceRequestCreated | Maintenance | Owner work queue and approved notification. |
| ListingSubmittedForReview | Marketplace, conditional | Review queue only if a submission/review lifecycle is approved. |

Processing rules:

- Domain changes, history and outbox events commit atomically. Rollback means none persist.
- Consumers tolerate duplicate delivery through durable uniqueness and record successful handling atomically with their database effects.
- Worker retries use bounded backoff and observable failure state. External delivery cannot be assumed exactly once; use provider idempotency where available.
- Availability events carry a revision. Matching/delivery re-read current eligibility so an old notice event cannot advertise a renewed tenancy's unit.
- A previously delivered notification cannot be “unsent.” Whether to mark it superseded or send a correction is a product decision. Detail links always enforce current visibility.
- Outbox payloads carry minimal identifiers and public facts, not NID files, credentials or previous-tenant identities.
- Audit retention, outbox processing retention and user notification retention are separate policies. Existing history is not replayed as new customer notifications during migration.

## H. Required migrations and data migration risks

Use **expand → evidence-based backfill → validate → switch readers/writers → contract**. Each stage requires a tested migration and application compatibility strategy. No migration is created in this review.

| Increment | Schema/backfill proposal | Gate and risk |
| --- | --- | --- |
| Access expansion | Add role catalogue, assignment and assignment history. Backfill existing role and approval facts without changing UserId. | Every old single-role query must be accounted for before allowing a second capability. Never let an old binary run against multi-capability data. |
| Physical inventory | Add stable UnitCode, nullable approved floor/shared attributes and amenity associations. | Deterministic code generation; do not infer floor from arbitrary UnitLabel, invent amenities or reinterpret free-text property type as an enum. |
| Listing dimensions | Add publication/moderation fields and offer-date semantics beside legacy columns. | Backfill Hidden using history. Future dates were previously excluded; do not expose them merely by deploying new columns. |
| Tenancy history/terms | Add terms, notice/renewal/agreement-purpose records and optional origin link. | Baseline terms represent currently recorded facts, not fabricated historical agreements. Leave unknown OriginListingId null. Distinguish legacy cancellations only with evidence. |
| Verification | Add submissions/documents/events and private storage configuration. | No historical account becomes identity-verified automatically. No media copying into NID storage. |
| Events | Add outbox/consumer deduplication and worker state. | Enable producers/consumers incrementally; no retrospective notification flood. |
| Matching/notifications | Add structured searches/matches and notification state. | Users have no saved preferences until they opt in. External channels remain unconfigured until approved. |
| Cleanup | Remove obsolete PrimaryRole/availability/status compatibility fields only after verified cutover. | Do not edit InitialSchema or drop history, receipt snapshots, command identities or old account references. |

Preflight on the real database must inventory row counts, migrations, FK validity, role values, duplicate identifiers/units, concurrent active-offer candidates, incomplete Hide history, Closed classification, unmatched receipt/allocation records and ledger totals. This review did not execute that preflight.

Take a recoverable backup and test restore before schema changes. Rehearse against a restored copy, compare financial totals/receipt content before and after, and test old/new application compatibility. Once new capability/notice data exists, reverting only the application binary is not necessarily safe; a maintenance window and forward repair may be safer than destructive rollback.

Seed only technical catalogues needed by approved capabilities and states. Do not create new Admins, NID approvals, saved preferences or demo users automatically. Preserve the operator-run Admin bootstrap and separate configurable demo fixture boundary.

## I. Backend and HTTP changes

| Module | Owns | Integration boundary |
| --- | --- | --- |
| Identity/Access | Credentials, account state, effective assignments, permission evaluation | Replace singular actor role with effective capabilities; keep stamp validation and fresh resource checks. |
| Verification | Evidence, review and private document access | Expose eligibility results, not raw documents, to other modules. |
| Properties | Physical inventory and owner relationship | Provide owned-unit queries and identity to tenancy/marketplace commands. |
| Marketplace | Offers, publication, moderation visibility, public DTOs, saved searches | Consume availability; never directly mutate tenancy to make an offer visible. |
| Tenancies | Contract lifecycle, effective terms, notice/renewal and availability facts | Own occupancy serialization; coordinate related listing effects within existing transaction boundaries. |
| Billing / Payments / Advances | Existing distinct financial aggregates | Retain shared transaction orchestration, balance rules and receipt creation. |
| Inquiries / Maintenance | Participant threads and tenancy repair requests | Reuse resource-based capability policies; no separate role-specific copies. |
| Notifications | Recipient records, delivery and deduplication | Consume safe committed events; no authority to approve payments or change tenancy states. |
| Administration | Permission-checked operational views and commands | Invoke domain services; do not bypass them with generic CRUD. |

Preserve existing routes initially. Replace role equality checks across services, projections, tenant lookup, counts, bootstrap detection and MVC policies before enabling dual-role accounts. Admin counts must distinguish **unique accounts** from **capability assignments** so totals are not misleading.

Proposed new command/query contracts, conditional on the relevant decisions:

| Contract | Purpose / safeguards |
| --- | --- |
| RequestAdditionalCapability; Approve/Reject/RevokeCapability | Explicit actor/target, approval state, dependency checks, version, history; no arbitrary role update. |
| SubmitVerification; ReviewVerification; ReadPrivateEvidence | Dedicated authorization, controlled upload/download, sanitized validation and access audit. |
| AddUnit / DuplicateUnitDraft | Copy editable physical template fields only; generate new identity, never copy occupancy, money, inquiries or verification approval. |
| GiveNotice / WithdrawNotice; ProposeRenewal / AcceptRenewal | Expected tenancy version, agreement evidence and explicit effective dates; serialize affected unit. |
| GetEffectiveAvailability | Shared public/private projections with different permitted fields. |
| Save/Update/DisableSearch | Actor-owned validated structured criteria, no client-supplied query expressions. |
| ListNotifications / MarkRead | Recipient-only access, bounded pagination, read state separate from delivery. |

Use existing MVC GET queries and antiforgery-protected POST commands. Add JSON only for an identified frontend interaction; do not create a speculative external API. New write contracts need explicit validation/not-found/forbidden/conflict outcomes, concurrency tokens and persistent idempotency where retryable effects demand it. Keep ownership derived from the authenticated actor and existing relationships.

## J. Frontend and dashboard changes

Use the current branding and reusable Blazor composition. Normalize navigation and data ownership before adding animation or dashboard widgets. Explicit workspace metadata should replace the URL-prefix shell heuristic.

| Surface | Navigation / contents |
| --- | --- |
| Public | Home, Find a Home, listing details, informational/help/policy pages, Login/Create account. No identity verification wall for browse. |
| Owner | Dashboard; Portfolio (Properties, Units, Listings); Rentals (Tenants, Tenancies); Money (Bills, Payments, Deposits & advance); Requests (Inquiries, Maintenance); Account. |
| Tenant | Home; Find a Home; My Rental (agreement, bills, payments, receipts, deposit/advance history, maintenance); Messages/Requests; Account. Saved searches appear when implemented. |
| Admin | Overview and authorized work queues: account approvals, existing listing moderation, narrow payment review, payout warnings; verification queues when implemented. No automatic private-inquiry/financial access. |
| Multiple capabilities | Workspace switcher using one session/account. Only effective capabilities appear; current workspace does not override permission checks. |

Owner dashboard actions should link to the authoritative pending records. Tenant home focuses on the current rental and upcoming obligations. Keep counts and summaries scoped to the selected capability/resource context; avoid duplicate records when a user holds several capabilities.

Listing wizard: choose/create Property → create/select Unit → rental offer → photos/review. Reuse existing inventory; show shared property facts read-only unless the user chooses the property-edit workflow. Save Draft should retain current validation until an explicit partial-draft policy replaces it. “Optional fields” does not silently make previously required address, bedroom or audience data optional.

Coming Soon needs an explicit date label distinct from “Available now,” plus policy-controlled inquiry actions. Do not show the outgoing tenant's name, rent history or notice details. Existing-thread users see the approved listing context independently of public eligibility.

Reported listings, disputes, risk flags, appointments and ownership-review queues are conditional features, not dashboard decorations backed by invented workflows. Self-service deletion remains the separate approved request/Admin-review scope with dependency blocking; normalization must not implement physical account deletion.

## K. Recommended implementation order and acceptance

1. **Approve the target and material decisions below.** Record which earlier rules each change supersedes. Freeze an inventory of existing routes, permissions, migration state and financial invariants.
2. **Add characterization and migration tests.** Cover current role/resource checks, financial atomicity, visibility, historical receipts and Closed refund rules. Establish real SQL concurrency tests; in-memory providers cannot prove SQL locking/index behavior.
3. **Normalize effective capabilities.** Expand/backfill membership, update every reader/policy/claim/UI branch, invalidate sessions as needed, then enable a second capability. Retain current resource boundaries.
4. **Extend physical inventory and guided authoring.** Stable UnitCode and approved physical attributes; reusing/duplicating unit templates. Keep existing unit IDs and offers.
5. **Introduce tenancy terms, notice/renewal and one availability policy.** Add lifecycle history and concurrency guards. Test renewal versus publication, activation and scheduled completion before exposing Coming Soon.
6. **Separate publication/moderation and cut over marketplace eligibility.** Preserve Hide/Restore semantics; deploy approved Coming Soon and filter behavior consistently to browse/details/images/inquiries.
7. **Add private verification where the approved trust gates require it.** This must precede enabling any newly verification-gated action. Keep account registration/approval and existing authentication intact.
8. **Add durable events, then saved searches and notifications.** Outbox must exist before notification-producing workflows are enabled. Start with the approved channel and event set, with stale-event suppression and deduplication.
9. **Finish operation queues and capability-aware dashboards.** Reuse the same command services. Complete responsive, accessibility and role/resource acceptance tests.
10. **Remove compatibility fields only after reconciliation.** Update canonical docs and run migration/restore rehearsal plus full regression tests before deployment.

Target scenario acceptance:

- Rakib creates Rahman Villa once and four Units with stable identities. A Whole House is also one Unit, not a separate backend system.
- Keramot browses F2-A anonymously; contacting follows account/permission gates without exposing private contacts or NID evidence.
- Creating/confirming and activating the tenancy uses the approved authority rules, preserves the unit identity and derives occupancy.
- An approved notice/end decision yields the specified future availability while current occupancy remains accurate. The brief's 1 December example passes only under the agreed end-date convention.
- A matching, opted-in saved search yields one permitted notification; unrelated users receive none and the outgoing tenant is absent from content.
- Renewal updates effective terms and future availability; delayed matching events cannot advertise superseded availability.
- Ending occupancy does not recreate inventory, clear debt, generate rent/proration or automatically publish a hidden/closed listing.
- A dual-capability user can use authorized owner and tenant contexts but cannot cross resource boundaries or self-review payments.
- A crash during financial confirmation leaves no partial receipt/allocation/confirmation. Duplicate commands and duplicate event delivery create no duplicate effects.
- Desktop/mobile navigation, keyboard operation, form validation and every public/private detail URL enforce the same rules as list pages.

## L. Genuine decisions and risks requiring clarification

These are consolidated product questions, not requests to select column types or index names. Technical naming, ordinary indexes, DTO shapes and implementation mechanics can be resolved by engineering.

| Group | Decision needed before dependent implementation |
| --- | --- |
| Capabilities and staff | Who can request/approve an additional Owner/Tenant capability? Can either be used before separate approval? What rights may Staff receive, and who grants/revokes them? On removal, which dependencies block removal and which historical reads remain? |
| Same-person relationships | With dual capabilities, may a user create an owner/tenant relationship with themselves? Existing payment self-review remains prohibited regardless of the answer. What approved process handles discovered duplicate human accounts? |
| Verification | Which actions require contact verification, NID verification or ownership verification? Who reviews each? What evidence, retention/removal and duplicate-identity handling policies apply? The system must not infer legal retention or mandatory NID browsing requirements. |
| Contract formation | Does a new tenancy require both-party confirmation, replacing current owner creation/activation, or retain the existing approval flow? Do Pending tenancies reserve future periods or remain nonexclusive? |
| Notice, completion and renewal | Who may give/accept/withdraw notice or agree renewal? Does EndDate mean last occupied day, and is there a turnaround interval? Is ending automatic on that date or dependent on confirmed handover? What happens when a renewal conflicts with a future pending tenancy/offer? |
| Coming Soon | May an occupied unit have a Draft/Published future offer, and what accepted evidence makes it eligible? Are details and new/reopened inquiries allowed before the date? This supersedes the existing future-date exclusion only after a clear decision. |
| Publication/moderation | Is prepublication Admin review now mandatory, and for which offers/edits? Does the unique active-offer slot include Paused/Hidden/PendingReview? How are existing offers grandfathered? Keep Restore-to-Paused unless explicitly changed. |
| Physical/filter semantics | Rooms/whole houses must be reconciled with the current minimum one bedroom/bathroom rule. Are bedroom/bathroom filters exact counts or minimums? Which new amenities/furnishing/floor/date filters and shared-vs-unit overrides are actually offered? |
| Notifications/matching | Which events, recipients and channels launch first? What move-in/date matching, consent, frequency, deduplication, read/delivery and retention behavior applies? What should users see when a previously delivered availability notice is superseded? |
| Conditional scope | Saved listings, viewing requests, listing reports, disputes, risk flags and ownership verification were examples without complete workflows. Select their release scope before modeling them. Financial adjustments and multi-bill allocation remain deferred unless explicitly promoted with rules. |

Key migration risks are unintended permission expansion, leaking private verification/tenant data, exposing previously hidden future offers, losing Hidden/Closed history during enum conversion, contradictory availability under concurrent renewal, duplicate notifications, and altering established financial identity. Preserve working functionality and resolve these at their phase gates instead of using a big-bang rewrite.

### Review result

The platform needs a focused extension and authorization refactor, not replacement of its shared rental/financial core. The first implementation increment should be the capability model and its full permission inventory after approval of the access decisions. Tenancy-driven future availability is the next major domain change. Verification and event-driven matching are new domains and should be introduced behind explicit scope and privacy boundaries.
