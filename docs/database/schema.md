# Finalized database schema documentation

**Normalization target — 8 October 2026:** [final product decisions](../decisions/normalization-product-decisions.md) require future additive migrations described in the [implementation plan](../normalization-implementation-plan.md). This file still describes the existing InitialSchema mapping, not the normalized target. Do not change an applied migration or infer that new capabilities, floors, reservations or verification records already exist.

Date: 4 October 2026. Status: finalized P0 persistence mapping; InitialSchema migration generated following the user's explicit migration instruction. Six material business decisions remain gated in section 25. Migration generation does not resolve them or authorize seeds, database application or application features.

## 1. Sources, precedence and status

Read: [PRD entry point](../PRD.md), [database entry point](../database-design.md), [consolidated review](consolidated-review.md), [verification](verification.md), [project tree](../project-tree.md), [README](../../README.md), [setup](../setup.md), their original PRD/database sources and the [architecture amendments](../architecture.md). The original requirements remain unchanged. This is the canonical current schema dictionary. It supersedes the previous inventory and stale D01–D14 technical-field placeholders, while preserving confirmed decisions and the six unresolved business workflows. The consolidated review remains the review record.

Labels used throughout:

- **CONFIRMED**: an existing business requirement or explicit user decision. Original statements are superseded where a later user decision differs.
- **PROPOSED TECHNICAL MAPPING**: the documented persistence/enforcement mapping for those requirements; it is a technical choice, not a newly confirmed business rule. It grants no additional permission or workflow.
- **GENUINE BUSINESS DECISION REQUIRED**: a remaining choice that changes behavior, permissions, privacy, financial effects or lifecycle. These are listed once in section 25; routine mappings are not questions.

The DbContext now contains the documented persistence model and InitialSchema migration. See verification.md for current model, migration and offline SQL checks. No SQL Server database has been created or updated; offline checks do not prove real database constraint execution or application financial invariants.

### Reconciliation of older statements

| Earlier source statement | Current reconciliation — CONFIRMED |
| --- | --- |
| Custom BIGINT users, required email, a password-hash column and one is_active flag | ASP.NET Core Identity; string user keys; optional email; required canonical phone; separate approval, enabled and lockout state. No independent password system. |
| Role changes TBD; framework role-table alternatives | Admin-only Landlord ↔ Tenant changes, approved atomically, mandatory reason, dependency blockers and session invalidation. One PrimaryRole user column; no role tables. |
| Multiple allocations per submission; non-cash targeting TBD | Every method requires a target bill and one full allocation to that target on confirmation. |
| Confirmation note and receipt labels TBD | Nonblank confirmation note, maximum 500; six receipt snapshots, generated bill description and RCP-{receipt ID}. |
| P0 corrections/deductions undecided or optional | Both excluded from P0. Immutability and existing approved manual refunds remain. |
| Image ordering/rich search P1; image parent/size/caption undefined | Approved P0 filters, listing-only images, exact byte limit, ordered slots, optional captions and approved metadata facets. |
| Only Active/Closed tenancy; future dates/overlap ambiguous | Pending/Active/Closed; multiple Pending allowed; only one Active per unit; historical date overlap allowed. |
| Notifications mentioned generally | No P0 notification entities/delivery. Authentication recovery delivery is separate. |
| Reporting timezone/refunds/deposits TBD | Asia/Dhaka month boundaries; confirmation date; prepaid receipts counted once; gross collections and separate refunds; deposits separate. |
| Idempotency scope/retention/failures TBD | UUID; actor + operation + key; successful results only; lifetime retention; failures roll back their command record. |
| Fixture/bootstrap/approval unspecified | Separate development/test initializer; configured phones/secrets; attributable Admin fixture approval; Enabled after approval; explicit operator bootstrap of Approved/Enabled Admin. |

The superseded technical-field alternatives in the previous schema register are replaced by the mappings below. Older source or architecture wording must be read against the explicit confirmed reconciliation above; already answered decisions are not reopened. PRD, original database design, proposal and architecture requirements are unchanged.

## 2. Common physical conventions

**PROPOSED TECHNICAL MAPPING** applies unless a field below explicitly records an already confirmed type:

| Concern | Mapping |
| --- | --- |
| Schema and names | dbo; original snake_case business table names, C# PascalCase entity properties; standard AspNet table names for Identity. Names are implementation details. |
| Business primary keys | Id BIGINT IDENTITY(1,1), required, except composite relationship keys. This preserves the original convention. |
| Account keys | Id and every UserId/actor FK NVARCHAR(450), using the approved string Identity model; never BIGINT. |
| Instants | DATETIME2(7), UTC, required unless event/state conditional. Application supplies creation/event instants unless a default was explicitly approved. Image CreatedAt alone has confirmed DEFAULT SYSUTCDATETIME(). |
| Effective dates | DATE for start/end/availability/billing month/due date/reported payment date. Asia/Dhaka determines business-day and calendar-month interpretation. |
| Money | DECIMAL(12,2), BDT. No floats or formatted amounts. Persisted receipt currency CHAR(3), constrained to BDT; no multi-currency product. |
| Text | Unicode for user-entered text. Case-insensitive collation for approved location/PropertyType comparisons; preserve stored input. No silent truncation. |
| Concurrency | ROWVERSION on mutable business aggregates as an additional stale-edit guard. Financial invariants use shared serialized transactions, not an untouched parent token alone. |
| Deletes | NO ACTION on business/actor/history FKs. P0 exposes no physical business-record deletion except explicit media removal/replacement. Identity support deletion, if configured by the framework, creates no account-delete permission. |
| Indexes | Cover each FK with an existing leading index or a targeted new index. Additional query indexes below are proposals, to validate against SQL Server plans. No automatic index per column. |
| History | Append-only category-specific events, retained for the associated record's life. Actual state-changing command and required events commit together. No catch-all AuditLog. |

Technical defaults never substitute for missing business decisions. No current-date SQL CHECK, date-overlap exclusion, generic Payment/Transaction table, global audit viewer or speculative P1 tables are proposed.

## 3. Identity, users and primary roles

**CONFIRMED business requirement:** one ApplicationUser extends IdentityUser. Admin, Landlord and Tenant are the only primary roles. Login uses email or phone. Phone is required, canonical E.164 and unique; email is optional, case-insensitive and unique when present. Identity manages passwords, cookies, lockout, tokens and security stamps.

**PROPOSED TECHNICAL MAPPING:** ApplicationUser → AspNetUsers; non-role IdentityUserContext configuration in the existing persistence project. No separate Users/Profile/Tenant/Owner/Role table. Business profiles fit the approved user fields.

| Columns | Type | Required/optional | Status/meaning |
| --- | --- | --- | --- |
| Id | NVARCHAR(450) | Required PK | CONFIRMED string key; length is proposed mapping. |
| FullName | NVARCHAR(120) | Required | CONFIRMED original profile field. |
| Email, NormalizedEmail | NVARCHAR(256) each | Optional | CONFIRMED 256 maximum; normalization and present-value uniqueness. |
| PhoneNumber | NVARCHAR(16) | Required | CONFIRMED canonical number only; proposed length accommodates leading + and E.164 digits. No raw/normalized duplicate column. |
| UserName, NormalizedUserName | NVARCHAR(256) each | Required in application model | CONFIRMED generated opaque internal username; framework normalization/uniqueness. No username login feature. |
| PasswordHash | NVARCHAR(MAX) | Optional until credentials exist | PROPOSED framework mapping; Identity creates it, never application hashing. |
| SecurityStamp, ConcurrencyStamp | NVARCHAR(MAX) | Framework-managed | PROPOSED preserve framework behavior; ConcurrencyStamp is an Identity concurrency token. |
| EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled | BIT each | Required | PROPOSED framework verification/security fields; no MFA product added. |
| LockoutEnd | DATETIMEOFFSET | Optional | PROPOSED framework mapping, independent from approval/disabled state. |
| LockoutEnabled, AccessFailedCount | BIT, INT | Required | PROPOSED framework lockout fields. |
| PrimaryRole | NVARCHAR(24) | Required | CONFIRMED single column; admin/landlord/tenant CHECK. |
| ApprovalStatus | NVARCHAR(24) | Required | CONFIRMED Pending Approval/Approved only. |
| IsEnabled | BIT | Required | CONFIRMED separate enabled status; name is proposed. |
| CreatedAt | DATETIME2(7) | Required | CONFIRMED creation time; proposed UTC mapping. |

**Keys/relationships/indexes — PROPOSED TECHNICAL MAPPING:** PK(Id); unique NormalizedUserName; filtered unique NormalizedEmail where non-null; unique PhoneNumber; index(PrimaryRole, ApprovalStatus, IsEnabled, Id) for permitted account queues. Required application normalization maintains email/phone pairs. Empty optional email is normalized to absence as an input representation, not a second account. Phone-format validation belongs to the authoritative normalization flow; a SQL pattern alone cannot prove a valid telephone number.

**CONFIRMED account defaults and rules:**

| Creation/change path | Approval | Enabled | Actor/history |
| --- | --- | --- | --- |
| Tenant/Landlord self-registration | Pending Approval | Enabled; immediate login | Registering account; registration/role assignment events. Protected actions blocked. |
| Landlord-created Tenant | Pending Approval | Enabled | Acting Landlord; Tenant establishes credentials. Initial credential flow is BR01. |
| Acceptance fixture | Explicit Admin account+role approval during setup | Enabled after approval | Approved Admin and timestamp; supplied secrets and phones. |
| Initial Admin bootstrap | Approved | Enabled | Operator identifier/source exception, section 18. No Admin self-registration. |
| Admin role change | New role approved in the same atomic workflow | Preserve enabled state | Landlord ↔ Tenant only; Admin actor/time/nonblank reason ≤500; refresh/invalidate sessions. |

Role changes are blocked by any owned property, participation in Pending/Active tenancy, or a Closed tenancy with outstanding balances/pending claims. Preserve all historical links; no promotion/demotion to/from Admin or role-dependent data cleanup. Current approval/enabled/resource checks apply independently of valid FKs. Admin privileges are the approved explicit operations, not unrestricted CRUD.

**History/dependencies:** account_lifecycle_history; every user FK matches Id. BR05 covers access to old records after a permitted role change.

### Identity support tables

**PROPOSED TECHNICAL MAPPING:** preserve the configured non-role framework shape, with consistent model options at runtime/design time. [Microsoft's Identity model reference](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0) documents non-role contexts and framework support relationships; support tables do not approve external providers.

| Entity/table | Columns and requiredness | Keys, FKs, constraints/indexes | History/dependency |
| --- | --- | --- | --- |
| IdentityUserClaim / AspNetUserClaims | Id INT IDENTITY required; UserId NVARCHAR(450) required; ClaimType/ClaimValue NVARCHAR(MAX) optional | PK Id; FK UserId→AspNetUsers; index UserId | Framework claims, not another primary-role source or business-event store. Depends on users. |
| IdentityUserLogin / AspNetUserLogins | LoginProvider/ProviderKey NVARCHAR(128) required; ProviderDisplayName NVARCHAR(MAX) optional; UserId NVARCHAR(450) required | Composite PK(LoginProvider,ProviderKey); User FK/index | Framework capacity only; no approved social-login integration or seed rows. |
| IdentityUserToken / AspNetUserTokens | UserId NVARCHAR(450), LoginProvider/Name NVARCHAR(128) required; Value NVARCHAR(MAX) optional | Nonclustered composite PK(UserId,LoginProvider,Name); user FK | Framework token persistence where used. Does not imply every reset token/OTP must be stored here. No sensitive token audit. |

Configure the 128-character token key facets consistently at runtime and design time. Map the token composite PK as nonclustered: its declared maximum Unicode width is 1,412 bytes, within SQL Server's 1,700-byte nonclustered-key limit but above its 900-byte clustered-key limit. This is a physical mapping choice, not a business decision. No AspNetRoles, AspNetUserRoles or AspNetRoleClaims. [SQL Server key limits](https://learn.microsoft.com/en-us/sql/sql-server/maximum-capacity-specifications-for-sql-server?view=sql-server-ver17).

## 4. Properties

**CONFIRMED business requirement:** an approved Landlord owns multiple properties; each has one owner. Location is stored here, not copied onto listings. Ownership transfer is excluded from P0.

**PROPOSED TECHNICAL MAPPING:** Property → properties.

| Column | Type | Required/optional | Status |
| --- | --- | --- | --- |
| Id | BIGINT IDENTITY | Required PK | CONFIRMED convention |
| LandlordId | NVARCHAR(450) | Required user FK | PROPOSED string mapping of CONFIRMED owner |
| Name | NVARCHAR(120) | Required | CONFIRMED dictionary |
| Address | NVARCHAR(255) | Required | CONFIRMED dictionary/public address |
| Area, CityTown | NVARCHAR(100) each | Required, nonblank | CONFIRMED |
| CreatedAt; RowVersion | DATETIME2(7); ROWVERSION | Required | PROPOSED |

**Keys/relationships:** LandlordId→AspNetUsers; Property 1:N Unit. Owner derives from the authenticated permitted workflow; client OwnerId does not grant ownership.

**Constraints/indexes:** required location checks; owner-role/approval authorization in services; index(LandlordId,Id), proposed index(CityTown,Area,Id). Case-insensitive contains search on Area/CityTown only; Address remains displayed. Leading-wildcard contains is not guaranteed an index seek; benchmark bounded projections instead of promising otherwise.

**History/dependencies:** no generic property-column audit. Retain identity for tenancy/bill/financial histories and receipt snapshots. No physical deletion, owner transfer or duplicate Owner table. Depends on accounts; units/listings depend on property.

## 5. Units

**CONFIRMED business requirement:** property has many units; label is unique within property. Unit supplies current public attributes. Occupancy is derived from Active tenancy, not an editable occupied flag. Default rent does not rewrite agreed rent or bills.

**PROPOSED TECHNICAL MAPPING:** Unit → units.

| Column | Type | Required/optional | Status |
| --- | --- | --- | --- |
| Id; PropertyId | BIGINT IDENTITY; BIGINT | Required PK/FK | CONFIRMED relationship; proposed mapping |
| UnitLabel | NVARCHAR(30) | Required | CONFIRMED |
| DefaultRent | DECIMAL(12,2) | Required, ≥0 | CONFIRMED |
| PropertyType | NVARCHAR(100) | Optional | CONFIRMED free text; preserve entered blanks/whitespace |
| Bedrooms, Bathrooms | INT each | Required, ≥1 | CONFIRMED whole numbers, no business maximum |
| Size | INT | Optional, supplied value >0 | CONFIRMED whole square feet, no business maximum |
| CreatedAt; RowVersion | DATETIME2(7); ROWVERSION | Required | PROPOSED |

**Keys/relationships/indexes:** PK Id; PropertyId→properties; unique(PropertyId,UnitLabel); proposed filter-support index(Bedrooms,Bathrooms,Id) with PropertyType/Size included where useful. Unit 1:N Tenancy and Listing. PropertyType contains matching is case-insensitive, with no enum/catalog/trim conversion. No separate size-unit column or geospatial fields.

**Rules/history/dependencies:** approved current-unit edits update public listing facts; historical receipts use their own snapshots. Unit is the serialization anchor for occupancy and Published-listing changes. No extra unit audit table; preserve related tenancy/listing histories. Depends on properties/accounts.

## 6. Listings and availability

**CONFIRMED business requirement:** unit-scoped listing owned through Unit→Property→Landlord. Lifecycle Draft/Published/Paused/Closed/Hidden; at most one Published listing per unit and only a vacant unit may be published. Availability is independent: Available/Not Available plus AvailableFrom. Images optional; at least one audience required even for Draft.

**PROPOSED TECHNICAL MAPPING:** RentalListing → rental_listings; no separate Availability entity.

| Column | Type | Required/optional | Status |
| --- | --- | --- | --- |
| Id; UnitId | BIGINT IDENTITY; BIGINT | Required PK/FK | CONFIRMED relationship |
| Title | NVARCHAR(200) | Required | PROPOSED technical bound for the title required by F10 |
| Description | NVARCHAR(MAX) | Required | PROPOSED mapping of F10 description; no new business maximum |
| AdvertisedRent | DECIMAL(12,2) | Required, >0 | CONFIRMED BDT |
| Status | NVARCHAR(24) | Required | CONFIRMED vocabulary; PROPOSED initial Draft mapping matching save/publish separation |
| AvailabilityStatus | NVARCHAR(24) | Required, default Available | CONFIRMED Available/Not Available |
| AvailableFrom | DATE | Conditional: required when Available | CONFIRMED; optional/retained when Not Available; no date default |
| CreatedAt; PublishedAt | DATETIME2(7) each | Required; optional until published | PROPOSED timestamps, full transitions kept in listing_activity |
| RowVersion | ROWVERSION | Required | PROPOSED |

**Keys/relationships/constraints:** PK Id; UnitId→units. Filtered unique(UnitId) WHERE Status='Published'. CHECK status/availability vocabularies and required AvailableFrom conditional. No OwnerId+Published uniqueness; no duplicated location, property type, owner or occupancy columns.

**Indexes:** proposed (Status,AvailabilityStatus,AvailableFrom,AdvertisedRent,Id), UnitId-leading lookup where not covered, and reverse audience search index from section 7. Current property/unit joins supply approved filters. Paging uses deterministic Id tie-breaking; indexes validated against the initial ~50,000-record workload.

**Important rules — CONFIRMED:** discovery/new inquiry/Closed-thread reopening/public details require an eligible visible/available listing; future AvailableFrom blocks them in Asia/Dhaka, including direct URLs. Date arrival neither publishes nor changes a status. Active tenancy creation/activation/reopening closes the Published listing atomically; Pending is not occupancy/reservation. Closing a tenancy does not republish listings. Not Available excludes new-inquiry eligibility even if a retained date has passed. Management and authorized history remain distinct from public visibility. Uploaded images remain publicly accessible as separately approved.

**History/dependencies:** listing_activity for defined creation/publish/pause/close transitions; moderation_history for Hide/Restore. Do not create audit for every title edit. Listing depends on unit/property/accounts and requires audience children transactionally. Existing Open posting in other unavailable states is BR04.

## 7. Listing audiences / For Whom

**CONFIRMED business requirement:** one to four distinct selections from Bachelor, Sub-let, Small Family, Large Family per listing, including Draft. Multiple selection is supported.

**PROPOSED TECHNICAL MAPPING:** ListingAudience → listing_audiences.

| Column | Type | Required/optional |
| --- | --- | --- |
| ListingId | BIGINT | Required FK |
| Audience | NVARCHAR(24) | Required allowed category |

**Keys/relationships/indexes:** composite PK(ListingId,Audience) ensures unique pair; FK ListingId→rental_listings; index(Audience,ListingId). CHECK only the four approved values; no new category/lookup seeds. Listing 1:1..4 audience rows.

**Rules/history/dependencies:** database keys/checks bound distinct allowed values but cannot guarantee at least one child. Listing creation/edit commits only with ≥1 audience; shared listing serialization prevents concurrent removals from producing zero. No independent category audit or additional user roles. Depends only on listing.

## 8. Listing images

**CONFIRMED business requirement:** listing-only public images, maximum four; JPEG/PNG; >0 and ≤4,194,304 bytes; ordered unique slots 1–4; optional captions ≤500; blank captions become NULL. Removed/replaced files and media records are permanently deleted, with no media history.

**PROPOSED TECHNICAL MAPPING:** ListingImage → listing_images; types below are already CONFIRMED except Id, ListingId and timestamp precision.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id; ListingId | BIGINT IDENTITY; BIGINT | Required PK/FK |
| StorageKey | NVARCHAR(500) | Required, globally unique |
| FileFormat | VARCHAR(4) | Required, JPEG/PNG; JPG normalizes to JPEG |
| FileSizeBytes | BIGINT | Required, >0 and ≤4,194,304 |
| DisplayOrder | TINYINT | Required, 1–4 and unique within listing |
| Caption | NVARCHAR(500) | Optional; blank→NULL |
| CreatedAt | DATETIME2(7) | Required; confirmed DEFAULT SYSUTCDATETIME() |

**Keys/constraints/indexes:** PK Id; FK ListingId→listing; unique(StorageKey), unique(ListingId,DisplayOrder); CHECK format/byte/range. Required unique slots plus 1–4 range enforce ≤4 rows even concurrently. StorageKey uses a proposed binary comparison and generated normalized relative key; public URL base is configuration, not stored hostname. A nonclustered key accommodates the 500-character key; see [SQL Server capacity reference](https://learn.microsoft.com/en-us/sql/sql-server/maximum-capacity-specifications-for-sql-server?view=sql-server-ver17).

**Rules/history/dependencies:** server verifies actual decoded format and size, not just MIME/extension. Keep slot sequence consecutive after removal, preserving surviving relative order/files. Reordering changes metadata only. SQL Server uniqueness is immediate: do not claim arbitrary slot swaps work simply because a transaction exists, or use forbidden temporary positions 0/5. Proposed constrained reorder procedure serializes listing, captures surviving rows, removes/reinserts metadata with the same IDs and approved slots inside the transaction (controlled identity-value preservation); files are not deleted for reorder. This technical procedure needs real SQL verification and grants no general media-history/delete API. Filesystem changes are not SQL-transactional: stage validated uploads, publish after required validation, and complete explicit deletion with failure handling. No shared-file references or second property-image allowance. Media rows have no retained-history FK dependencies.

## 9. Tenancies

**CONFIRMED business requirement:** tenant-account/unit relationship; effective dates independent from creation; Pending/Active/Closed; one Active/unit; historical date overlap allowed. Closure never settles money or claims.

**PROPOSED TECHNICAL MAPPING:** Tenancy → tenancies.

| Column | Type | Required/optional | Status |
| --- | --- | --- | --- |
| Id; UnitId; TenantId | BIGINT IDENTITY; BIGINT; NVARCHAR(450) | Required PK/FKs | CONFIRMED relationships |
| StartDate; EndDate | DATE each | Required; optional except ordinary completed move-out | CONFIRMED dates; EndDate≥StartDate when supplied |
| AgreedRent | DECIMAL(12,2) | Required, >0 | CONFIRMED independent from unit rent |
| BillingDay | TINYINT | Required, 1–28 | CONFIRMED |
| Status | NVARCHAR(24) | Required | CONFIRMED Pending/Active/Closed |
| CreatedAt; ClosedAt | DATETIME2(7) each | Required; required iff currently Closed | PROPOSED current lifecycle timestamp |
| RowVersion | ROWVERSION | Required | PROPOSED |

**Keys/relationships/constraints/indexes:** FK UnitId→units, TenantId→users; owner derives through unit/property; no separate landlord identity. Filtered unique(UnitId) WHERE Status='Active'; CHECK allowed status, billing day, EndDate relation and ClosedAt conditional; indexes(TenantId,Status,Id), (UnitId,Status,Id). No Pending uniqueness, exclusion of overlapping date ranges, or unique tenant constraint.

**CONFIRMED lifecycle:** future start→Pending. Authorized Landlord activates on/after StartDate; no scheduler. Landlord alone may cancel Pending→Closed without activation and with cancellation history. Cancelled future tenancy reopens to Pending after both-party agreement. Reopening to Active still checks occupancy; prior closure retained. Ordinary active move-out records EndDate; pending cancellation does not invent an early EndDate violating StartDate. Keep closure history separately from current dates/timestamp. No automatic proration/late fee/refund/forgiveness/republication.

**History/dependencies:** tenancy_activity and tenancy_agreements/acceptances; references from bills/payments/ledgers/maintenance. Parties cannot be reassigned, and ownership transfers are excluded. Unspecified post-closure/Pending write permissions are BR03; no generic tenancy PUT.

## 10. Both-party agreements and acceptance

**CONFIRMED business requirement:** in-app text ≤2,000, separate acceptance by both tenancy parties for reopening or an agreed bill due-date change; record parties, times and affected change. No document upload/email/signature mechanism.

**PROPOSED TECHNICAL MAPPING:** TenancyAgreement → tenancy_agreements and AgreementAcceptance → agreement_acceptances. Separate acceptance rows avoid collapsing two independent decisions into one boolean.

| Table | Columns, types and requiredness |
| --- | --- |
| tenancy_agreements | Id BIGINT IDENTITY PK; TenancyId BIGINT FK required; Kind NVARCHAR(24) required: Reopen/DueDateChange; AgreementText NVARCHAR(2000) required; InitiatedByUserId NVARCHAR(450) FK required; LandlordPartyId/TenantPartyId NVARCHAR(450) FKs required; CreatedAt DATETIME2(7) required; BillId BIGINT FK conditional for DueDateChange; PreviousDueDate/ProposedDueDate DATE conditional for DueDateChange; ExpectedTenancyStatus NVARCHAR(24) conditional for Reopen; AppliedAt DATETIME2(7) optional until successful application; RowVersion required. |
| agreement_acceptances | AgreementId BIGINT required FK; ParticipantUserId NVARCHAR(450) required FK; AcceptedAt DATETIME2(7) required. |

**Keys/relationships/indexes:** acceptance nonclustered composite PK(AgreementId,ParticipantUserId), accommodating the declared 908-byte key above SQL Server's 900-byte clustered-key limit; agreement FKs→tenancy/bill/users; index(TenancyId,CreatedAt,Id), BillId filtered lookup and party/initiator FK indexes; acceptance participant index. CHECK known kind, conditional bill/date fields and distinct party IDs.

**Rules/history/dependencies:** validate exact current parties, matching bill tenancy, stored text/change, both acceptances and current expected state before applying. Accepted text/change is immutable; altered proposal requires new agreement/acceptance rather than silently reusing assent. Stale agreement application fails and does not override current due date/state. Agreement→state update→event commit atomically and apply at most once. No expiry, automatic acceptance, approval hierarchy or withdrawal workflow invented. Snapshot party references are traceability for the agreement, not participant transfer. Dependencies: users/tenancy and bill where applicable; application events reference agreement.

## 11. Bills and charge lines

**CONFIRMED business requirement:** one bill per tenancy/month with rent and optional itemized utilities/services; total from charge lines. Agreed due-date changes require both-party evidence. Payment state and overdue state are independent.

**PROPOSED TECHNICAL MAPPING:** Bill → bills; BillItem → bill_items.

| Table | Columns, types and requiredness |
| --- | --- |
| bills | Id BIGINT IDENTITY PK; TenancyId BIGINT required FK; BillingMonth DATE required, first day of month; DueDate DATE required; CreatedAt DATETIME2(7) required; RowVersion required. |
| bill_items | Id BIGINT IDENTITY PK; BillId BIGINT required FK; ChargeType NVARCHAR(24) required rent/electricity/water/service/other; Description NVARCHAR(160) required; Amount DECIMAL(12,2) required, ≥0. |

**Keys/relationships/constraints/indexes:** bill FK→tenancy; line FK→bill; unique(TenancyId,BillingMonth); CHECK month day=1 and category/amount. Bills 1:1..N lines, enforced transactionally at posting, with required rent line under F04; no speculative unique category restriction. Proposed index(DueDate,TenancyId,Id) for authorized overdue queries; BillId line index covering Amount. Indexes do not calculate aggregates.

**Rules:** posted lines immutable in P0; separate due-date agreement update does not rewrite amount/financial identity. No draft financial bill state added. Do not store independently editable total/outstanding or one mutually exclusive Paid/Overdue field. Payment state derives from total and applied amounts; overdue uses business due date and positive remaining obligation, independently. Clock passage changes a projection without fabricating a user audit event. No automatic bill scheduler, penalty, interest or proration.

**History/dependencies:** bill_activity captures creation, confirmed financial effects and agreed due-date change; DueDateChange references agreement with old/new dates. Lines supply receipt description snapshot. Depends on tenancy; claim/allocation/prepaid rows point to bill. BR03 covers new billing outside Active state.

## 12. Payment submissions / claims

**CONFIRMED business requirement:** manually reported external cash/bank/bKash/Nagad/other payments. Tenant or Landlord submits for their authorized tenancy, always against one persisted target bill. Landlord reviews Tenant submissions; Admin exception reviews Landlord submissions. No self-review, Admin submission, gateway or automatic verification.

**PROPOSED TECHNICAL MAPPING:** PaymentSubmission → payment_submissions; no generic Payment entity.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id; TenancyId; TargetBillId | BIGINT IDENTITY; BIGINT; BIGINT | Required PK/FKs |
| SubmittedByUserId | NVARCHAR(450) | Required FK; actor, not necessarily tenant |
| Amount | DECIMAL(12,2) | Required, >0 |
| PaymentDate | DATE | Required reported external date, not report confirmation date |
| Method | NVARCHAR(24) | Required cash/bank/bkash/nagad/other |
| ReferenceNote | NVARCHAR(120) | Optional |
| Status | NVARCHAR(24) | Required submitted/confirmed/rejected; default submitted |
| ReviewedByUserId; ReviewedAt | NVARCHAR(450); DATETIME2(7) | Conditional review FK/time |
| ConfirmationNote; RejectionReason | NVARCHAR(500); NVARCHAR(255) | Conditional; distinct fields |
| CreatedAt; RowVersion | DATETIME2(7); ROWVERSION | Required |

**Keys/relationships/indexes:** tenancy, target bill, submitter and reviewer FKs; target must belong to same tenancy. Proposed index(TenancyId,Status,CreatedAt,Id); TargetBillId index; actor/reviewer indexes. Reviewer/submitter roles, approval/enabled state, matching tenancy and ownership are service checks, not proven by a user FK.

**CONFIRMED state constraints:** Submitted has NULL reviewer/time/rejection reason and no allocation/receipt. Confirmed has reviewer/time and nonblank confirmation note, rejection reason NULL, one receipt/full positive allocation. Rejected has reviewer/time/nonblank rejection reason and no allocation/receipt. Proposed CHECK also leaves ConfirmationNote NULL outside confirmation and Reviewer≠Submitter when populated. No new claim states; rejected claim is replaced with a new submission, not silently re-reviewed.

**Rules/history/dependencies:** confirmation uses stored TargetBillId; never accepts a replacement bill/amount to bypass intent. Re-read current outstanding; excess blocks confirmation, does not silently reject/reallocate/split/create credit. Full confirmed amount equals the submission amount in the proposed confirmation command; no editable confirmation amount or implicit reduction is introduced. Any separate submitted-claim correction workflow requires approval; the documented replacement rule applies to rejected claims. Financial facts become immutable on confirmation; no generic update of posted submissions. financial_activity captures submission/confirmation/rejection; related bill_activity only for approved relevant bill events. Depends on accounts/tenancy/bill; creates allocation/receipt/idempotency result atomically. BR03 governs state-specific new writes after closure.

## 13. Payment allocations

**CONFIRMED business requirement:** exactly one positive full allocation per confirmed submission, entirely to stored target; zero on Submitted/Rejected. No multi-bill allocation/excess conversion for any method.

**PROPOSED TECHNICAL MAPPING:** PaymentAllocation → payment_allocations.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id; PaymentId; BillId | BIGINT IDENTITY; BIGINT; BIGINT | Required PK/FKs |
| Amount | DECIMAL(12,2) | Required, >0 |

**Keys/constraints/indexes:** PaymentId→payment_submissions, BillId→bills; unique(PaymentId), BillId lookup covering Amount. Original unique(PaymentId,BillId) alone is insufficient and is superseded by single-source uniqueness. No redundant tenancy/tenant columns.

**Rules/history/dependencies:** allocation bill equals stored target, tenancy context matches, amount equals confirmed amount and does not exceed current outstanding. Unique prevents a second allocation but does not ensure one exists; application confirmation transaction creates it. Immutable allocation; own financial_activity reference plus relevant bill history. Depends on confirmed submission/bill/serialized balance; does not independently count as another collection.

## 14. Receipts

**CONFIRMED business requirement:** one read-only receipt issued on successful confirmation; historical financial presentation unchanged by future labels/relationships. Approved six labels; numbering RCP-{receipt ID}. No receipt for pending/rejected payment.

**PROPOSED TECHNICAL MAPPING:** Receipt → receipts; no receipt document-upload entity.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id; PaymentId | BIGINT IDENTITY; BIGINT | Required PK/FK |
| ReceiptNumber | NVARCHAR(32) | Required, unique; proposed persisted computed RCP- plus Id |
| IssuedAt | DATETIME2(7) | Required confirmation time |
| ConfirmedAmount; Currency; PaymentMethod | DECIMAL(12,2); CHAR(3); NVARCHAR(24) | Required immutable approved financial presentation |
| TenantNameSnapshot; LandlordNameSnapshot; PropertyNameSnapshot | NVARCHAR(120) each | Required approved snapshots matching source lengths |
| UnitLabelSnapshot | NVARCHAR(30) | Required approved snapshot |
| BillDescriptionSnapshot | NVARCHAR(MAX) | Required generated charge-item-label summary |
| BillingMonthSnapshot | DATE | Required approved snapshot, first day of month |

**Keys/relationships/indexes:** PaymentId→submission; unique(PaymentId), unique(ReceiptNumber). Traceability chain is receipt→submission→target bill/tenancy→unit/property/users; no duplicate independent BillId/TenantId needed. Snapshot fields serve presentation, not replacement foreign keys. ConfirmedAmount>0, Currency='BDT', approved method CHECK.

**Rules/history/dependencies:** computed receipt number is a technical way to derive RCP-{identity} without temporary nullable number or annual sequence; preserve Id permanently. Generated summary joins BillItem.Description ordered by stable line Id, with a readable delimiter; no source Bill description field, no silent truncation. Dates/money/method captured at confirmation. Receipt and original history never refreshed or deleted. Both authorized parties read receipts; internal Admin review details remain restricted. Receipt issuance is recorded with the existing confirmation activity, not a second collection. Depends on successful submission/allocation and source labels at the issuing instant.

## 15. Prepaid rent ledger

**CONFIRMED business requirement:** distinct received/applied/refunded ledger; own tenancy Landlord records manual exchanges. Apply prepaid to a same-tenancy bill atomically, never overdrawing ledger or bill. Received counted once when confirmed; later application is not another collection. Gross report plus separate refunds.

**PROPOSED TECHNICAL MAPPING:** PrepaidLedgerEntry → prepaid_ledger.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id; TenancyId; BillId | BIGINT IDENTITY; BIGINT; BIGINT | Required PK/tenancy FK; bill conditional |
| EntryType | NVARCHAR(24) | Required received/applied/refunded |
| Amount | DECIMAL(12,2) | Required, >0 |
| RecordedByUserId; RecordedAt | NVARCHAR(450); DATETIME2(7) | Required actor/time; RecordedAt is confirmation instant for Received |
| Note | NVARCHAR(255) | Optional |

**Keys/constraints/indexes:** FKs→tenancy, bill if supplied, user actor; CHECK Applied requires BillId. Received/Refunded may optionally reference a same-tenancy bill; non-null reference alone does not allocate. Index(TenancyId,RecordedAt,Id) covering EntryType/Amount; filtered BillId lookup; actor FK index.

**Rules/history/dependencies:** immutable committed entries; prepaid balance=received−applied−refunded≥0. Serialized tenancy anchor protects all writers; applying also locks bill and checks both totals. financial_activity links each specific ledger entry; bill_activity for Applied. Reports use Received.RecordedAt converted to Asia/Dhaka, refunds separately; no separate ConfirmedAt or unallocated cash-credit feature. Depends on tenancy/account and bill for applications/references; BR03 governs writes outside Active state.

## 16. Security deposit ledger

**CONFIRMED business requirement:** distinct manual Landlord-confirmed received/refunded entries and nonnegative balance. Deposits do not pay monthly bills or enter rental-collection totals. Deductions excluded from P0.

**PROPOSED TECHNICAL MAPPING:** DepositLedgerEntry → deposit_ledger.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id; TenancyId | BIGINT IDENTITY; BIGINT | Required PK/FK |
| EntryType; Amount | NVARCHAR(24); DECIMAL(12,2) | Required received/refunded; Amount>0 |
| RecordedByUserId; RecordedAt | NVARCHAR(450); DATETIME2(7) | Required actor/time |
| Note | NVARCHAR(255) | Optional |

**Keys/constraints/indexes:** tenancy/user FKs; allowed type/positive amount CHECK; index(TenancyId,RecordedAt,Id) covering EntryType/Amount and actor FK index. No BillId or deduction entity/type.

**Rules/history/dependencies:** immutable originals; balance=received−refunded≥0 under tenancy serialization. Deposit receipts/refunds reported separately, not accounting income. financial_activity targets the actual entry; no automatic refund/settlement on closure. Depends on tenancy/account; no provider integration. BR03 governs post-closure write permissions.

## 17. Maintenance requests and updates

**CONFIRMED business requirement:** Tenant opens own-tenancy request; relevant Landlord transitions Open→In Progress→Resolved, with dated history visible to both parties. Opening event required. No repair attachments.

**PROPOSED TECHNICAL MAPPING:** MaintenanceRequest → maintenance_requests; MaintenanceUpdate → maintenance_updates.

| Table | Columns, types and requiredness |
| --- | --- |
| maintenance_requests | Id BIGINT IDENTITY PK; TenancyId BIGINT required FK; OpenedByUserId NVARCHAR(450) required FK; Category NVARCHAR(24) required plumbing/electricity/structure/other; Description NVARCHAR(MAX) required; Status NVARCHAR(24) required open/in_progress/resolved, default open; CreatedAt DATETIME2(7) and RowVersion required. |
| maintenance_updates | Id BIGINT IDENTITY PK; RequestId BIGINT required FK; ActorUserId NVARCHAR(450) required FK; FromStatus NVARCHAR(20) optional only for opening; ToStatus NVARCHAR(20) required; Note NVARCHAR(255) optional per original dictionary; CreatedAt DATETIME2(7) required. |

**Keys/constraints/indexes:** request FK→tenancy/user; update FK→request/user. CHECK approved values and opening FromStatus NULL→ToStatus open. Unique filtered(RequestId) WHERE FromStatus IS NULL bounds one opening event; creation transaction guarantees existence. Subsequent updates require previous status; authorized transitions do not invent request reopening. Index(TenancyId,Status,Id), (RequestId,CreatedAt,Id), actor/opening-user FK indexes.

**Rules/history/dependencies:** request+opening update commit together; update current state and append transition event together. Normal updates cannot replace prior history. Original optional Note column is not silently made mandatory; a future required resolution-note change would be product scope, not necessary to invent now. Depends on tenancy/current participants/accounts; BR03 covers maintenance associated with Closed/Pending tenancy.

## 18. Defined histories

**CONFIRMED business requirement:** preserve defined events and actor/time/required old/new values/reasons. No generic field-by-field audit or catch-all table. Retain for record life. Both authorized tenancy parties see selected bill/payment/prepaid/deposit/tenancy events; internal account/moderation history is Admin-only. Inquiry history is participant-only.

**PROPOSED TECHNICAL MAPPING common event columns:** Id BIGINT IDENTITY PK; owning entity FK required; EventType NVARCHAR(48) required CHECK from the defined set; ActorUserId NVARCHAR(450) required FK except initial account bootstrap; OccurredAt DATETIME2(7) required; Reason NVARCHAR(500) optional except defined mandatory events. Parent/time/Id index and actor FK index on each table. Typed value columns below replace a blob snapshot of every entity. No synthetic actors for passage of time.

| Table/entity | Parent and additional columns (PROPOSED TECHNICAL MAPPING) | Defined event set / access (CONFIRMED behavior) |
| --- | --- | --- |
| bill_activity / BillActivity | BillId BIGINT required FK; PaymentId/AllocationId/PrepaidEntryId/AgreementId BIGINT conditional FKs; PreviousDueDate/NewDueDate DATE conditional; affected Amount DECIMAL(12,2) conditional | Created, PaymentConfirmed, PaymentRejected, PaymentAllocated, PrepaidApplied, DueDateChanged. Both own-tenancy parties; old/new due dates for agreed change. Distinct event rows do not add collections. |
| tenancy_activity / TenancyActivity | TenancyId BIGINT required FK; PreviousStatus/NewStatus NVARCHAR(24) conditional; AgreementId BIGINT conditional FK; StartDate/EndDate DATE event snapshot fields as applicable | Created, Activated, Closed, PendingCancelled, Reopened. Both own-tenancy parties; cancellation is a closure event with prior Pending, preserving EndDate/closure history. No speculative party-change workflow. |
| account_lifecycle_history / AccountLifecycleEvent | AccountUserId NVARCHAR(450) required FK; ActorUserId optional only for bootstrap; Source NVARCHAR(48) required; OperatorIdentifier NVARCHAR(200) optional except bootstrap; PreviousRole/NewRole NVARCHAR(24), PreviousApproval/NewApproval NVARCHAR(24), PreviousEnabled/NewEnabled BIT conditional | Registered, CreatedByLandlord, DemoCreated, RoleAssigned, Approved, RoleChanged, Enabled, Disabled, BootstrapCreated/BootstrapApproved. Admin-only. Role changes and enable/disable require nonblank reason ≤500. |
| financial_activity / FinancialActivity | PaymentId, AllocationId, PrepaidEntryId, DepositEntryId BIGINT nullable typed FKs; exactly one source reference; Amount DECIMAL(12,2) conditional | SubmissionCreated/Confirmed/Rejected; AllocationCreated; PrepaidReceived/Applied/Refunded; DepositReceived/Refunded. Approved business events are visible to tenancy parties; no internal Admin secrets. |
| listing_activity / ListingActivity | ListingId BIGINT required FK; PreviousStatus/NewStatus NVARCHAR(24) conditional; ActorUserId required FK | Created, Published, Paused, Closed. Supports the approved listing lifecycle. No universal listing-edit audit or invented public history page; own-owner lifecycle context only. |
| inquiry_activity / InquiryActivity | InquiryId BIGINT required FK; PreviousStatus/NewStatus NVARCHAR(24) conditional | Created, Closed, Reopened. Inquiry participants only; message posting actor/time already on immutable message rows. |

**Constraints/enforcement:** CHECK event-specific required/reference/state/reason shape, event values and exactly-one financial source. Each typed FK indexes its leading reference where needed. Actor/target context and approved visibility are checked in services. No arbitrary TargetEntityType + unchecked string ID. Financial source derives tenancy through actual FK, not an independently conflicting TenancyId.

**Bootstrap exception — CONFIRMED:** only BootstrapCreated/BootstrapApproved permit NULL ActorUserId; require nonblank OperatorIdentifier, bootstrap Source, event time and affected account. Normal events require user actor; never fabricate a prior Admin. Plain operator label is attribution metadata, not an application identity or new role.

**Dependencies:** each event table depends on its parent and typed financial/agreement references; state transitions and events commit atomically. No correction/reversal events in P0. Mapping an event in multiple authorized histories is presentation/traceability, not multiple financial collections. BR05/BR06 concern authorization/privacy, not FK names or event-column types.

## 19. Administration and moderation

**CONFIRMED business requirement:** account approval/status management, operational counts, listing metadata review, Hide with reason and Restore to Paused. Explicit exceptions: Admin-only defined role change; Admin review of Landlord-submitted payments. No impersonation, private-inquiry inspection by default, generic finance CRUD or Admin payment submission.

**PROPOSED TECHNICAL MAPPING:** ModerationEvent → moderation_history; no separate Admin account table or settings table.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id | BIGINT IDENTITY | Required PK |
| ListingId; AccountUserId | BIGINT; NVARCHAR(450) | Conditional target FKs; exactly one populated |
| ModeratorUserId | NVARCHAR(450) | Required FK to users |
| Action | NVARCHAR(24) | Required Hide/Restore/Disable/Enable |
| Reason | NVARCHAR(500) | Required, nonblank; account maximum confirmed, listing bound proposed |
| PreviousStatus; NewStatus | NVARCHAR(24) each | Conditional listing lifecycle values |
| PreviousEnabled; NewEnabled | BIT each | Conditional account state |
| OccurredAt | DATETIME2(7) | Required |

**Keys/constraints/indexes:** typed target FKs with XOR target CHECK; action/target/previous-new shape checks. Listing index(ListingId,OccurredAt,Id), account index(AccountUserId,OccurredAt,Id), moderator index. No generic unvalidated target IDs. Hide/Restore target listing; Disable/Enable target account. Apply action and append event atomically, even if an additional account-category event is also required.

**Rules/history/dependencies:** Hide doesn't delete conversation or tenancy; Restore appends a new event and changes to Paused, not Published. Account disable is separate from approval/Identity lockout; no history deletion. Full internal moderation history stays authorized-Admin-only; the original owner sees the approved listing hide reason, not unrestricted admin history. Counts are queries, not stored statistics tables. Depends on users/listings and account events; additional unapproved administrative CRUD is not an unresolved default permission grant.

## 20. Inquiries and messages

**CONFIRMED business requirement:** independent private threads between initiating Tenant and listing owner; multiple threads for same Tenant/listing; no reservations, booking, scheduling or real-time messaging. Open/Closed history retained; Closed prohibits posting and reopens only on eligible listing.

**PROPOSED TECHNICAL MAPPING:** ListingInquiry → listing_inquiries; InquiryMessage → inquiry_messages.

| Table | Columns, types and requiredness |
| --- | --- |
| listing_inquiries | Id BIGINT IDENTITY PK; ListingId BIGINT required FK; TenantUserId NVARCHAR(450) required FK; Status NVARCHAR(24) required Open/Closed, proposed initial Open; CreatedAt DATETIME2(7) required; ClosedAt DATETIME2(7) required iff current Closed; RowVersion required. |
| inquiry_messages | Id BIGINT IDENTITY PK; InquiryId BIGINT required FK; SenderUserId NVARCHAR(450) required FK; Body NVARCHAR(2000) required; SentAt DATETIME2(7) required. Maximum 2,000 confirmed; nonblank validation proposed as ordinary message validation, no trimming/content rewrite. |

**Keys/constraints/indexes:** listing/tenant/message sender FKs. No Owner FK duplication since transfer excluded and owner derives through listing/unit/property. CHECK statuses and ClosedAt relation; indexes(ListingId,CreatedAt,Id), (TenantUserId,CreatedAt,Id), (InquiryId,SentAt,Id), sender FK. Never unique(TenantUserId,ListingId).

**Rules/history/dependencies:** only authorized participants; no client arbitrary participant membership. Disabled participants cannot create/post; others may continue existing Open thread, without automatic closure. Hidden listing blocks creation/reopening but does not stop existing eligible Open posts. No automatic reopening on availability. Public listing date/visibility restrictions do not delete inquiry history. Messages immutable; no message edit/delete/read-receipt feature added. inquiry_activity captures create/close/reopen. Depends on listing/account/ownership and state-aware policies; BR04/BR05 cover remaining material access choices.

## 21. Persistent financial idempotency

**CONFIRMED business requirement:** UUID keys; unique actor+operation+key, not aggregate; matching replay returns recorded result, different aggregate/payload conflicts. Successful records retained for financial-record life. Failure rolls back command record and effects; later retry revalidates current state.

**PROPOSED TECHNICAL MAPPING:** FinancialCommandResult → financial_command_results, supporting approved confirm/reject/prepaid/deposit commands only.

| Column | Type | Required/optional |
| --- | --- | --- |
| Id | BIGINT IDENTITY | Required PK |
| ActorUserId; Operation; IdempotencyKey | NVARCHAR(450); VARCHAR(48); UNIQUEIDENTIFIER | Required; approved uniqueness scope |
| TenancyId | BIGINT | Required FK financial context |
| RequestPaymentId; RequestBillId | BIGINT each | Conditional request FKs by operation |
| RequestFingerprint | BINARY(32) | Required server-generated hash of canonical semantic request |
| ProcessingStatus | VARCHAR(16) | Required technical Processing/Succeeded; only Succeeded may remain committed |
| CreatedAt; ProcessedAt | DATETIME2(7) each | Required; ProcessedAt conditional until success within transaction |
| ResultPaymentId; ResultPrepaidEntryId; ResultDepositEntryId | BIGINT each | Conditional typed FKs; one result category appropriate to command |

**Keys/constraints/indexes:** unique nonclustered(ActorUserId,Operation,IdempotencyKey); FK context/result relationships with required typed command shape checks; indexes on remaining request/result/tenancy FKs. Fingerprint includes target context, amount/date/method and other semantic inputs for that command; deterministic serialization, not arbitrary JSON order. No credentials or entire HTTP body stored.

**Rules/history/dependencies:** insert command identity under same SQL transaction as all effects; concurrent duplicate waits for committed identity then compares and returns existing result, or revalidates after rollback. Authorize replay with current account/resource policy. An in-progress request receives bounded retryable transport feedback if it cannot wait; no durable failed-command table or blind write retry. Success completes status/result/time and commits. A success reference reconstructs an immutable command outcome, not an assertion that mutable current status never changes. No arbitrary expiry or cache-only guarantee. Committed-status restriction is a controlled service transaction contract, not falsely claimed to be expressible as a CHECK that also permits transient Processing. Depends on users/tenancy/actual financial result and shared locking. Not a general API logging store.

## 22. Transaction and invariant mapping

**CONFIRMED:** after every committed approved write, bill outstanding, prepaid balance and deposit balance remain nonnegative, including concurrent requests and retries. Financial facts/history/receipt/results commit together; lifecycle alone has no financial settlement effect.

**PROPOSED TECHNICAL MAPPING:** explicit SQL Server transaction; parameterized update/held lock reads; global lock order Unit → Tenancy → Bill → PaymentSubmission, each category sorted by ID. All writers use the same anchors. Tenancy serializes both ledger calculations; Bill serializes applied amounts; Unit serializes Active occupancy/Published listing. Use unique indexes as structural backstops, not substitutes for aggregate validation.

| Command | Anchors and atomic work |
| --- | --- |
| Create/activate/reopen Active tenancy | Unit→Tenancy; current eligibility/occupancy; state; close Published listing; required lifecycle/history; agreement if required. |
| Publish listing | Unit→listing; owner/approval/vacancy/current visibility; status/history. Pending does not occupy unit. |
| Post bill | Tenancy; approved lifecycle permission; unique month; bill + all lines + creation activity. |
| Confirm submission | Tenancy→stored Bill→Submission; idempotency identity; reviewer/target/current balance; full allocation; immutable receipt snapshots; reviewer/status/note; financial/bill events; result. |
| Reject submission | Tenancy→Submission; authorized review/reason/state; review/event/idempotency result; no receipt/allocation. |
| Apply prepaid | Tenancy→Bill; both authoritative balances/current context; immutable Applied row/events/result. |
| Receive/refund ledger funds | Tenancy; authorized entry/nonnegative result; ledger/history/result. Optional prepaid Bill reference is context, not allocation. |
| Due-date agreement/reopen agreement | Relevant unit/tenancy/bill anchors; exact proposal/party acceptances/current state; apply-once timestamp/state/event. |

Outstanding = sum(bill items) − confirmed allocations − prepaid Applied. Prepaid = Received − Applied − Refunded. Deposit = Received − Refunded. Aggregate children separately before joins. No editable cached balance or correction term in P0. Normal row CHECK cannot safely enforce aggregate sums across concurrent child inserts; verification must exercise actual SQL Server writers.

## 23. Notifications, corrections and other excluded entities

| Area | CONFIRMED scope | PROPOSED TECHNICAL MAPPING / PK, FKs, columns, constraints, indexes, history and dependencies |
| --- | --- | --- |
| P0 notifications | None; inquiry history is not delivery/read state | No entity/table/job/provider. PK/FKs/columns/indexes not applicable. Future notification model must be separately approved. Authentication OTP/reset delivery uses Identity mechanisms/adapters, not Notification rows. BR06 concerns an unresolved product warning, not permission to introduce delivery. |
| Adjustments/reversals | Excluded from P0 | No Adjustment/Reversal/Transaction supertable, command, active correction enum or speculative corrective history. Original facts stay immutable; future correction records must link originals and define effects/actors/approval before modeling. Existing received/refunded ledger entries remain approved exchanges, not generic transaction reversals. |
| Move-out deductions | Excluded from P0 | No deduction table or deducted deposit type; no automatic debit of deposit/bill. Future scope separate. |
| Meter/rates, appointments, saved listings, listing reports, printable settlement | Deferred P1 | No P0 entity/key/API/history merely for future convenience. Existing moderation history is not a report-listing model. |
| Reports/dashboard totals | Query projections over confirmed actual records | No stored Income/Collection/Statistics tables. Asia/Dhaka half-open month intervals, no claim/allocation double counting; snapshots identify historical receipts. |

## 24. Seed/demo data, structure and verification limits

**CONFIRMED:** ≥5 Tenant and ≥2 Landlord accounts for acceptance. Demo initializer is development/test-only, separate from migrations; credentials in local secrets/environment configuration, unique E.164 phones supplied by configuration. Admin approves account+role during setup and accounts become Enabled after approval. Initial production Admin is Approved/Enabled through explicit operator-run Identity command, with operator/source history exception. No passwords, hashes, phones or live production accounts inserted through migrations; no role rows for the PrimaryRole CHECK.

**PROPOSED TECHNICAL MAPPING:** fixture initializer later uses real Identity UserManager and authorized application command paths, deterministic fixture references and configured inputs; it must not bypass reviewer separation or manufacture Actor IDs. Fixture Admin reviews Landlord-submitted payments only under the approved exception. Tenant self-registration/initial credentials remain separate from Landlord-created account setup. Use supplied per-account credentials only in the development fixture path; no password-sharing product feature.

The original Farhana/Imran/Green Lane House sample is retained as a test fixture concept, not mandatory production rows: bill 17,200; unconfirmed 10,000 leaves 17,200 and no receipt; confirmed 10,000 leaves 7,200; prepaid Applied 2,000 leaves 5,200, prepaid 1,000 and deposit 15,000. A later confirmed 5,200 pays the bill. Prepaid Received 3,000 enters collections once, not again at application. Research evidence of 20 participants/10 tenants is documentation, not a table or user seed.

**Structure/dependencies:** persistence entities now occupy the existing Domain feature folders, with EF mappings/context/migrations in Infrastructure/Persistence and Identity-specific ApplicationUser in Infrastructure/Identity. Domain does not depend on Identity or EF. Future orchestration belongs in Application and MVC/JSON contracts in Web; schema tests use the existing integration-test project. No separate API service/database or new architectural boundary was added.

**Future verification — PROPOSED TECHNICAL MAPPING:** runtime/design-time Identity options match; inspect generated SQL/snapshot only after approval. Validate real SQL FKs/filtered uniqueness/conditional CHECKs; transactions guarantee child/receipt existence; concurrent confirmation/prepaid/refund/publish/activation; idempotent replay and payload mismatch; immutable snapshots; constrained image reorder; category visibility/bootstrap exception; fixture counts and amended PRD acceptance scenarios. Test rollback on injected failures. Daily hosted backups remain confirmed; retention/recovery/provider choices are operational work, not speculative schema entities.

## 25. Consolidated genuine unresolved business decisions

**Subsequent user-confirmed resolution:** BR01–BR06 below are retained as the historical review register. Their affected workflows are now governed by the [6 October rental-module decision amendment](../rental-modules.md#confirmed-decision-amendment). The user confirmed invitation/privacy, state permissions (Closed refunds only), inquiry continuation, current-role access and payout warnings, plus the exact role-change blocker set. No persistence model or InitialSchema change was required. Account-deletion scope is a separate pending product/schema review; it is not one of these historical six gates.

Only the following six material issues remain flagged here. They do not reopen confirmed field/type/role/scope decisions. Each issue identifies the affected behavior; no option is selected by this review. Existing facts/history can be modeled while the affected workflow stays gated.

### Account onboarding and privacy

| ID / label | What is confirmed | Exact remaining decision and impact |
| --- | --- | --- |
| BR01 — GENUINE BUSINESS DECISION REQUIRED | Landlord may create Tenant; required phone; Tenant owns initial credentials; Pending login permitted once credentials exist; no inferred invitation/email workflow | Define how that Tenant proves control and establishes the first password, and handles an already registered identifier. Determines onboarding UI, credential-verification/pending-setup behavior and whether extra persisted onboarding state is necessary. Framework token/column choices alone cannot approve a workflow. |
| BR02 — GENUINE BUSINESS DECISION REQUIRED | Landlords may search globally only for minimum information needed to associate an existing Tenant | Define permitted search inputs and returned tenant fields, including masking/visibility of phone/email and whether Pending Approval accounts may be associated. This changes cross-owner privacy and tenancy creation eligibility. Do not expose complete profiles/finances by default. Search/index implementation is routine once the projection is approved. |

### Lifecycle and ongoing access

| ID / label | What is confirmed | Exact remaining decision and impact |
| --- | --- | --- |
| BR03 — GENUINE BUSINESS DECISION REQUIRED | Closure preserves obligations/claims; both parties may perform specifically authorized post-closure actions; Pending is not Active; original billing targets Active tenancy | Define allowed operations by Pending/Closed state: new bill creation, new payment submission, existing-claim review, prepaid/deposit received/applied/refunded entries, new maintenance/status updates and permitted tenancy information edits. Preserve already-approved cancellation/reopening/activation rules. Different answers change financial writes/access; generic post-closure CRUD would invent behavior. Existing history readability is not a grant of all writes. |
| BR04 — GENUINE BUSINESS DECISION REQUIRED | Existing Open inquiries may continue while listing is Hidden; Disabled participant cannot post; new/reopen requires eligible listing | Determine Open-thread posting when the listing is Paused/Closed/Not Available or occupied, or AvailableFrom moves into the future. The explicit Hidden exception does not settle all these states. Preserve history and no automatic closure; the remaining choice changes participant communication eligibility. |
| BR05 — GENUINE BUSINESS DECISION REQUIRED | Admin may switch Landlord↔Tenant only after blockers clear; retain prior records; permissions depend on role and business relationships | Define access to settled old tenancy/financial history and existing inquiry threads after role change: historical read access versus continued posting/business actions as an old participant. Current-role-only denial or relationship-only continued writes are materially different and neither should be silently inferred. No transfer/reassignment is approved. |

### Unresolved payout warning

| ID / label | What is confirmed | Exact remaining decision and impact |
| --- | --- | --- |
| BR06 — GENUINE BUSINESS DECISION REQUIRED | C07 conditionally mentions an unpaid required payout warning/status visible to other Landlords; no P0 dedicated notifications; no automatic legal/financial settlement | Define whether this warning is in P0 at all; if included, define the recorded obligation, triggering condition, actor/resolution rules, permitted viewers and disclosed fields. Determines a real financial/status entity and cross-owner privacy. It cannot be inferred from ordinary unpaid bills, global tenant search or a pending claim, and cannot introduce a notification provider automatically. |

These six are workflow/permission/privacy decisions. Column lengths, spelling, names, index order, enum serialization, typed history FKs, timestamp precision, receipt formatting and idempotency mechanics are proposed technical mappings above and are not additional business questions. Recovery provider/session policy and hosting/backup operational settings belong to their later implementation/deployment review, not a reason to expand the P0 database now.

**Implementation gate:** the user's subsequent instruction authorized generation of the persistence model and InitialSchema migration. No database application, account, credential, executable seed, authentication workflow or business feature was implemented. Resolve the six material items before implementing their affected workflows. Row constraints do not substitute for service authorization, immutable-write controls, serialized aggregate validation or atomic receipt/history creation.
