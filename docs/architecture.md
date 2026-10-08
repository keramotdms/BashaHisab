# BashaHishab: Proposed Architecture and Requirements Analysis

**Normalization amendment — 8 October 2026:** the [final product decisions](decisions/normalization-product-decisions.md) now govern the normalization target; follow the [phased implementation plan](normalization-implementation-plan.md). The dates, approvals and implementation gates below describe the historical foundation stage. Preserve the current layered monolith while migrating behavior incrementally.

**Status:** Architecture approved by the user; structural foundation authorized on 4 October 2026.  
**Initial analysis:** 3 October 2026. **Requirements revision:** 4 October 2026.  
**Implementation gate:** The user subsequently approved this architecture and authorized project foundation only. Business features, unresolved schema decisions, migrations and production publication remain outside the current authorization.

## Sources and precedence

The original three documents were read in full:

| Reference | Source | Scope |
| --- | --- | --- |
| PRD | [BashaHishab_PRD_v1.0 (1).md](../BashaHishab_PRD_v1.0%20%281%29.md) | v1.0, 1 October 2026; sections 1–13, F01–F12, AC01–AC15. |
| DB | [BashaHishab_Database_Design_v1.0.md](../BashaHishab_Database_Design_v1.0.md) | ER diagrams, dictionary, integrity rules, flows and open questions. |
| Proposal | [CSE 2291_ SOFTWARE DEVELOPMENT II (1).pdf](../CSE%202291_%20SOFTWARE%20DEVELOPMENT%20II%20%281%29.pdf) | All 17 pages; requirements, stack, scope, planning/deliverables. |

This revision also incorporates the user's 4 October C01–C18 decisions, supplementary database-review decisions, and follow-up answers. Both attached notes were read in full: [historical-record/delete rules](C:/Users/Betopia/.codex/attachments/2b7cbe3f-6585-4739-940b-cba5cd225ee2/Pasted%20text.txt) and [date/state rules](C:/Users/Betopia/.codex/attachments/d6be6622-5840-401f-84c1-1f732407acd3/Pasted%20text.txt). Their requirements are incorporated below, so attachment access is not necessary to understand the architecture.

Explicit user decisions supersede original conflicts. Bracketed alternatives and conditional examples are not approvals. The follow-up expressly leaves **role changes, additional Admin permissions, P0 correction actors/approval/effects, and P0 deductions TBD**. It expressly approves **Pending → Active → Closed**, at most one Active tenancy/unit and overlapping historical date ranges.

`Claude.md` requires thin controllers, service business logic, separated persistence, centralized authorization, documented contracts, migrations, safe secret handling and appropriate tests. At initial analysis its expected docs/PRD.md, docs/database-design.md and docs/proposal.md were absent; foundation now provides source entry points at those paths. No application code or workspace AGENTS.md was found at initial analysis. Original PRD/DB/PDF files remain unchanged; this document consolidates amendments and records required reconciliation rather than claiming their dictionaries are complete or their PDF has been updated.

- **A. Confirmed requirements:** Original requirements as explicitly amended by the user; incomplete details remain qualified.
- **B. Technical decisions:** Proposed implementation structure and safeguards, without new business permissions.
- **C. Items requiring clarification:** Remaining product choices, design/contract gaps and risks.

## A. Confirmed requirements

### A1. System overview and scope

BashaHishab supports public rental discovery, private listing inquiries, owner-created tenancies, monthly bills, manual payment claims/review, separate prepaid-rent/security-deposit ledgers, maintenance, reports and restricted administration. The journey is listing → inquiry → offline agreement → tenancy → billing/payment/repair → closure, with reopening under agreed rules.

The academic deliverable now includes **local acceptance and hosted production for real users**. Demonstrations/acceptance fixtures remain fictional. Production does not imply verified property ownership, legal obligations, online collection or accounting revenue recognition.

Original P0 F01–F12 is amended by Identity recovery/approval, actual image uploads/order, expanded public search, Pending tenancy lifecycle, durable histories, receipt snapshots, persistent cash bill intent and financial deduplication. P0 corrections/deductions remain incompletely defined; their control principles do not authorize active workflows.

Dedicated P0 notifications: **none**. Meter readings/rates, appointments, saved listings, user reports of listings, inquiry notifications and printable settlement data remain P1; no speculative P0 tables/endpoints. Image ordering and approved public search are explicitly P0 now.

Excluded: gateways/automatic transfer verification, WhatsApp, AI, government/title verification, generated legal agreements, native apps, advanced real-time messaging/presence, maps/geocoding/coordinates/distance search, documents/repair attachments/arbitrary uploads. Required email/SMS OTP **authentication recovery** amends the original SMS exclusion for this purpose only; no general notification provider or channel is selected.

### A2. Main user types, roles and permissions

| User type | Primary role | Confirmed scope |
| --- | --- | --- |
| Visitor | None | Public eligible Published listing search/details/images; no protected data or inquiry creation. |
| Landlord/property/flat owner | landlord | Own properties/units/listings/inquiries; minimal global tenant lookup/create/association; tenancies, bills, owner claim review, advances, maintenance and own reports. |
| Prospective tenant | tenant | Approved discovery and own inquiries, without reservation or automatic tenancy. |
| Current/former tenant | tenant | Own tenancy/bill/receipt/ledger/repair history and explicitly permitted workflow writes, including eligible post-closure actions. |
| Admin | admin | Original PRD account/count/listing moderation, plus explicitly confirmed account+role approval/admin-controlled account creation. Additional permissions TBD. |

One primary role/account: admin, landlord or tenant. Flat Owner is a business/profile concept where applicable, not a separate authorization role/table. Application/admin controls assignment; users cannot self-edit roles. Later role changes remain TBD. No staff, co-owner, organization or property-manager role/impersonation is inferred.

Every protected business action validates account approval, enabled status, role, ownership/participation and workflow eligibility. Owner tenancy scope follows property → unit → tenancy; tenant scope follows membership. Inquiry messages are participant-only. Admin is not an unrestricted access bypass and has no default private-message access, payment confirmation or posted-finance editor.

Landlords may globally search tenants, exposing only approved minimum fields for association. Exact fields remain undefined. C07's conditional warning does not authorize disclosure of unrelated finance/history.

### A3. Authentication and account lifecycle

Use ASP.NET Core Identity and custom ApplicationUser derived from the appropriate IdentityUser configuration. Identity owns hashing, credential validation, security stamps, lockout, tokens and cookies. No separate custom password system.

| Concern | Approved requirement |
| --- | --- |
| Identifiers | Required unique phone in approved international/E.164 form; optional unique case-insensitive email. Either can log in to the same account. |
| Self-registration | Landlord/Tenant role-specific paths; immediate successful-registration login, but account remains Pending Approval. |
| Business authorization | Pending users cannot perform protected business actions until Admin approves both account and role. Public visitor capabilities remain public. |
| State separation | Approval, enabled/disabled, Identity lockout/authentication are independent, not one is_active boolean. Disabled users cannot authenticate or use active-account actions; existing sessions must not bypass this. |
| Admin/demo | Admin accounts admin-controlled, not self-registered. Demo creation/approval covers account and assigned role. |
| Owner-created tenants | Owner may create Tenant account; tenant sets initial credentials. No owner password sharing, invitation/email credential workflow inferred. Secure credential-establishment flow still needs definition. |
| Recovery/changes | Secure time-limited email and SMS/phone OTP reset; verify new email/phone; current password required for ordinary change, except verified reset. Providers/security parameters open. |
| Sessions | Identity Secure/HttpOnly cookies, logout invalidates current session; approved expiry/persistence/security-stamp policy and failed-login mechanisms. Exact policy values open. |
| History | Registration, role assignment, approval and enable/disable events; permitted role changes if later approved. No password/token/OTP material in business events. |

### A4. Core workflows and lifecycle

| Workflow | Confirmed rule |
| --- | --- |
| Property/unit | Owner-scoped creation/management; unique label/property; default rent independent of agreed tenancy rent and past bills. Occupancy derives from Active tenancy. |
| Listings | Draft/Published/Paused/Closed/Hidden. Original identity is a unit; at most one Published listing/unit, only own eligible vacant unit. Many Published listings per owner allowed. Explicit availability does not replace occupancy/visibility checks. |
| Inquiry | New thread only on available/visible listing; repeated tenant/listing threads independent. Open/Closed; either participant closes. Closed readable, no posting; eligible participant may explicitly reopen only when listing available/visible. Preserve all events/messages. |
| Hidden/disabled | Hidden prevents new/reopen but does not close Open threads or block eligible participants' existing-thread posts. Disabled user cannot create/post; other eligible participant may continue. Re-enable does not reopen. Retained history does not override disabled login restrictions. |
| Pending tenancy | Future-start record is Pending, not Active/Closed; creation timestamp independent of effective start. Pending is not occupancy or reservation. |
| Activation | Pending → Active when effective date reached, via approved application workflow, with no other Active tenancy/unit. Trigger/operator/retry mechanism needs definition; no manually editable status or scheduler inferred. |
| Active creation | Current/backdated tenancy allowed; one Active/unit enforced. Create/start and close Published listing atomically. Activation similarly closes Published listing atomically. Pending's listing effect remains open. |
| Historical overlap | Date ranges may overlap; no date-range exclusion, automatic termination or historical date rewrite. Active uniqueness and historical overlap are distinct. |
| Bills | One bill/tenancy/month with rent/itemized utilities/service, due date and outstanding. No automatic proration, penalties/interest/fees or bill-generation scheduler. |
| Due-date change | No unilateral change during active lease; both parties' written agreement required. Recorded change preserves agreement/audit under defined workflow. Mechanism remains open. |
| Bill states | Payment state (Unpaid/Partially Paid/Paid) independent of due state: Partially Paid + Overdue valid. Overdue itself creates no charge. |
| Closure | Active → Closed/end date/time/history. Preserve outstanding and pending claims; no automatic forgiveness/rejection/settlement/refund/reversal. No automatic listing republication. |
| Post-closure | Both parties may perform specifically authorized actions; no arbitrary historical/financial edits. Exact action matrix needs definition. |
| Reopening | Both parties agree; new event retains closure; no financial effect. Active reopen enforces one Active/unit; agreement mechanism remains open. |
| Maintenance | Open → In Progress → Resolved with actor/status/time/note history; no invented states/unrestricted transitions. |
| Moderation | Hide with recorded reason; restore to Paused for owner review. Current state and durable new event; retain prior hide/restore. Approved disable/re-enable gets corresponding history. |

Multiple Pending/unit, Pending cancellation/billing/listing eligibility, activation conflict resolution and written agreement capture are not specified. No automatic eviction/closure or Pending reservation priority.

C07's conditional payout warning has no defined obligation/trigger/fields/recipients or approved P0 delivery. No cross-owner warning/blacklist/payout/notification may be implemented merely because minimal global lookup exists.

### A5. Payment requirements, advances and reporting

Claims describe manually exchanged cash/bank/mobile-service payments, not provider-verified transfers. Submitted claims leave balances/receipts unchanged. Original tenant submission/owner review remains. C06 references multiple cash-recording roles without listing them; DB permits landlord-attributed cash entry. Precise non-tenant cash permission remains open.

Cash claims require the tenant's selected target bill persisted via direct required FK. Confirmation reads that stored target, never a reviewer-supplied replacement. Revalidate existence/eligibility, tenant/tenancy/reviewer and current outstanding. Full confirmed amount allocated to one bill. Excess/ineligible target blocks confirmation and preserves intent for explicit resolution; no automatic claim rejection, amount change, split/reassignment/unallocated-credit/advance conversion. Whether the revised FK contract also applies identically to bank/mobile claims needs confirmation; original initial UI remains single-bill.

| Claim state | ReviewedBy/ReviewedAt | RejectionReason | Receipt |
| --- | --- | --- | --- |
| Submitted/Pending | Both NULL | NULL | None |
| Confirmed | Both required | NULL | Exactly one |
| Rejected | Both required | Required | None |

Original canonical claim values submitted/confirmed/rejected; Pending is a display synonym, distinct from tenancy Pending. Explicit submit/confirm/reject commands; rejected claims replaced by new submission under original PRD, no silently reopened review. ConfirmationNote separate from RejectionReason; required/optional confirmation note remains undecided.

Confirmation atomically validates stored target/current balance, creates positive full allocation and receipt snapshot, records reviewer/time/status/history. Unique receipt FK prevents more than one; service transaction guarantees one exists for every confirmation. Any failure rolls back all effects.

Prepaid received/applied/refunded and deposit received/refunded/(approved deductions) are separate ledgers. Bill outstanding and both balances remain nonnegative under every writer/concurrent commit. Prepaid application checks same-tenancy bill and both balances atomically. Deposits never automatically pay monthly bills. Received/refunded entries are manually confirmed external exchanges.

Posted original finance/charge lines/allocations/receipts are immutable under normal editing/deletion. Adjustment and Reversal are distinct original-linked events preserving actor/reason/time/type-direction/amount/status/approval where required. Direction can represent approved increases/decreases without editing originals. P0 correction actors/approval/effects and deduction inclusion are TBD; no active endpoint/schema from principles alone.

Collections use calendar month of confirmation/collection in the approved business timezone; confirmed only, each financial identity once. Prepaid receipt counted when confirmed collected, not again on application. Deposits require explicit transaction/report classification, not automatic rental income. Unrecorded exchanges excluded. “Rental income” is operational collections, not legal/tax/accounting recognition. Refund/correction treatment remains to be defined.

Validate cross-table roles/approval/status, ownership, actor versus claimant, matching target-bill/allocation/prepaid tenancy and participant membership, including transaction-time checks. Valid separate FKs do not prove business consistency.

### A6. Frontend and backend modules

| Module | Frontend | Backend |
| --- | --- | --- |
| Accounts | Registration/login/recovery/verified changes, approval state, admin approval. | Identity, independent business gates, primary-role assignment/history. |
| PropertyUnits | Owner records/minimal tenant search/create/association. | Ownership, attributes/location, occupancy/association. |
| Marketplace/Media | Public cards/details/filters, owner editor/image upload/order/replace/remove. | Eligible state transitions/public projections/media lifecycle. |
| Inquiries | Own chronological threads/close/reopen. | Participants/repeated threads/history/posting limits. |
| Tenancies | Pending/Active/Closed detail/activity and approved commands. | Effective dates/activation/occupancy/listing transaction/history. |
| Billing | Itemized bills, independent payment/overdue/activity. | Unique month/shared calculations/posted-line protection. |
| Payments/Receipts | Bill-target claim/review/historical receipt. | Intent/state/allocation/receipt/history transaction. |
| Advances | Separate views/approved received/apply/refund. | Common serialized nonnegative balances; deductions gated. |
| Maintenance | Submit/track/owner board/timeline. | Authorized lifecycle/status-history. |
| Reports | Own dashboards/collections/balances/occupancy/repairs; admin counts. | Scoped aggregate semantics/no double counting. |
| Admin | Account approval/status/listing moderation/counts. | Explicit policies and durable administrative events, not generic CRUD. |

Responsive mobile/desktop required; prospective tenants have discovery/inquiries and empty bills/repairs. Pending Approval is distinct. No Stitch assets/tokens exist; functional reusable UI, no fabricated Stitch conformity.

### A7. Search and file/media requirements

Explicit separate Area, City/Town, Address. Public details: property/unit type, bedrooms/bathrooms, rent/price, size, availability, location/images. Filters: location (area/city/address as applicable), price, bedrooms, bathrooms, property type, For Whom (Bachelor/Sub-let/Small Family/Large Family). No extra filters/private contact/geospatial functionality. Define authoritative property/unit/listing source for each field; availability type/date interaction, type vocabulary/size unit/For Whom cardinality remain open.

P0 actual property/listing uploads: JPG/JPEG or PNG, **4 MB maximum each; four active images maximum per property/listing**. Server format/size validation before storage; authorized operations; explicit deterministic order. Public images do not grant private-record access. Replacement/removal permanently deletes old media/file/application access; no versions/history. Active media retained while associated. Shared versus separate property/listing image set/count, exact MB bytes, replacement failures and backup deletion require design.

### A8. Database entities, relationships and history

Original DB has 13 entities, PRD adds four outlines. New Identity/history/media/idempotency requirements mean **17 is not the final table count**.

| Entity/concept | Relationships and revised needs |
| --- | --- |
| ApplicationUser/Identity | Single account/primary role with separate approval/enabled/lockout; replace custom password-store assumptions; normalized identifier uniqueness. |
| properties/units | Owner → properties → units, labels/default rent/explicit facts/location; no editable occupancy flag. |
| tenancies | Tenant + unit; Pending/Active/Closed, effective dates/current lifecycle/history; many financial/maintenance records. |
| bills/bill_items | Tenancy/month unique; itemized immutable posted lines; independent payment/due projections and events. |
| payment_submissions | Tenant/tenancy/recording actor/reviewer; required cash TargetBill FK and state checks. |
| payment_allocations | Confirmed claim → stored-target same-tenancy bill; full positive amount/unique pair. |
| receipts | Exactly one confirmed claim/unique number; financial FKs plus approved historical presentation snapshots. |
| prepaid_ledger/deposit_ledger | Separate tenancy ledgers; prepaid applied bill FK; common nonnegative/concurrent rules. |
| maintenance_requests/updates | Tenancy/reporting tenant; actor/from-to/time history. |
| rental_listings | Original one unit; owner via property; explicit facts/availability/visibility and Published-unit uniqueness. |
| listing/property images | Exactly one approved association; four/order/type/size/path/time; deletable per C11; final association model pending. |
| listing_inquiries/inquiry_messages | One target/tenant/owner participants; repeated threads, append-only posts and close/reopen events, no tenant+listing uniqueness. |
| scoped bill/tenancy/account/financial histories | Defined event/entity/actor/time/necessary old-new/reason, category permissions/retention; no catch-all AuditLog. |
| moderation history | Target/moderator/action/reason/time/old-new; durable events, separate current target state. |
| adjustment/reversal concepts | Distinct original-linked traceable direction/status/approval; active scope/effect TBD. |
| financial command deduplication | Actor/operation/scope/key/status/result/reference/times; persistent scoped uniqueness. |

Use configured standard Identity tables as required; they are not redundant business Role/Tenant tables. No generic Payment/AdvancePayment/Owner/FlatOwner merely for Proposal terminology. Tenant = account+role/tenancy; Payment = claims/confirmed allocations; AdvancePayment = separate ledgers. Identity user key versus original BIGINT actor FKs needs deliberate configuration/mapping.

Business SQL conventions: BIGINT IDENTITY, NVARCHAR, DATETIME2, DATE, BIT, DECIMAL(12,2) BDT, supported CHECK statuses. ER enum/varchar is shorthand, not migration spec. Structural constraints include first-day billing month, billing day 1–28, positive/required fields, review-state checks, unique bill month/receipt/allocation pair, filtered unique Active tenancy/unit and Published listing/unit. No generic overlap exclusion.

Server validates start <= end/lifecycle/context/roles. Active requires start/no current ClosedAt; Closed requires closure time/event; Pending preserves future effective start. Reopen keeps closure history. Paid via prepaid is valid without a claim receipt; receipt requirement applies to confirmed claim, not every paid bill.

History covers defined bill/tenancy/financial/moderation/account events, not all column/UI changes. Append-only retained for associated record lifetime unless amended; actors remain identifiable. User-visible own business history differs from restricted administrative history; exact event/category access and receipt fields need mapping. No blanket universal log exposure.

Receipts snapshot approved displayed historical values at confirmation alongside FKs. Later names/labels/descriptions do not refresh snapshots. Corrections don't rewrite original receipts. Snapshot required display fields only, not entire related rows/private data/images.

| Relationship | Delete requirement |
| --- | --- |
| Financial history/records → actors | Preserve resolvable identity; no cascade erasing history. |
| Adjustment/reversal → original | Restrict original deletion. |
| Allocation → source; receipt → confirmed claim | Restrict posted finance/receipt deletion. |
| Bill/tenancy/financial history → record | Restrict; close/pay does not delete. |
| Moderation/account history → actor/target | Preserve prior events and actor identity. |
| Listing → inquiries → messages | No cascading conversation-history loss. |
| Images → approved parent | Permanent removal/replacement under C11; no media-history retention. |

Before migration choose exact FK action/nullability/parent-child deletability per relationship and aggregate impact. Restrictive/no-action where required; disable accounts instead of destroying historical actors. No account deletion, invented Deleted User actor or universal soft-delete fields. Nonfinancial deletion needs its approved workflow/dependency review.

### A9. Security, integrations, testing and deployment

Identity security/verification; approval/enabled/resource checks; server input allowlists; cookie-write antiforgery; parameterized EF/SQL; Razor encoding; non-executable safe uploads; login/inquiry/message limits; secrets outside source/frontend/logs. No national ID/full payment account required. Fictional demos; consent/minimization for research.

No selected payment/business provider. Required authentication email/SMS delivery still needs provider/cost/configuration; absence of dedicated notifications does not remove it. Git/GitHub is development tooling.

Local+hosted production on MVC/SQL Server/EF Core, modern Chrome/Edge/Firefox/Brave/Chromium. Initial approximately **50,000 records/users/items**, scale beyond; table/load/concurrency distribution unknown. Bounded queries/pagination/filtering/indexes required; no invented SLA/throughput.

**Daily hosted backups** and documented restoration; retention/coverage/media deletion, time-based RPO/RTO if required, providers/topology open. “100%” is not RPO/RTO. Basic production logs/errors, not mandatory advanced monitoring or 24/7 operations.

Team **3–5**; nine weeks planning reference. Acceptance **five tenants/two owners minimum**, separate from developers/research. Research **20 participants minimum including 10 tenants**; remaining 10 roles follow approved plan, no automatic app accounts. Course deliverables include research/requirements, use cases/ER/schema, working app/database/source, setup/user docs/SQL reports, test results and report/demo/presentation.

## B. Proposed technical decisions

### B1. Application architecture and major decisions

One modular layered MVC application/SQL Server database, Razor frontend and consumer-justified JSON within it. Separate responsibilities logically; no separate API deployment or duplicate data layer. Shared database transactions coordinate financial and unit/listing rules; hosted load readiness still required.

```mermaid
flowchart TD
    Browser[Desktop/mobile browser] --> Web[MVC queries and commands]
    Web --> Security[Identity approval and resource policies]
    Security --> Services[Feature application services]
    Services --> Data[EF Core and transaction coordinator]
    Data --> SQL[(SQL Server)]
    Web --> Views[Razor and view models]
    Views --> Browser
    Services --> Media[Validated public media storage]
    Security --> Delivery[Approved authentication delivery adapter]
```

| Decision | Proposal and review dependency |
| --- | --- |
| D01 Stack | C#/MVC/Razor/EF/SQL/Bootstrap/small JS; exact supported compatible versions before implementation. |
| D02 Deployment | Modular monolith; provider/topology/load shape to review, not demo-only assumptions. |
| D03 Identity | ApplicationUser/standard configured stores, single primary role; key/session/provider policies open. |
| D04 Projections | Immutable sources, derived balances/Active occupancy, independent overdue/payment; Pending activation/availability details open. |
| D05 Finance | Common aggregate locks/deterministic order/persistent deduplication; actual SQL tests. |
| D06 Privacy | Public projections/minimal tenant lookup/category histories; fields/access matrix reviewed. |
| D07 Media | Safe references/actual JPEG-PNG validation/order/count/deletion; association/failure/backup policy open. |
| D08 Time | Propose UTC events, business-timezone month converted to half-open [start,next start) query; business timezone needs approval, not inferred from client Asia/Dhaka. |
| D09 History | Category-owned events/minimal approved receipt snapshots; no generic all-column audit. |
| D10 Gate | Architecture approved and structural foundation authorized; review remaining product/relational/contracts/deployment specifications before affected business implementation. |

### B2. Frontend architecture

The approved Blazor design direction adds static server-rendered components within the existing MVC Web project. Shared visual components live under `Views/Shared/Components`; MVC retains routing, forms, antiforgery, validation and controller/service integration. See [Frontend design](frontend-design.md). No separate frontend deployment or business-layer change is introduced.

Feature controllers/input/view models and Razor folders; reusable layout/cards/galleries/money/status/validation/history partials. Views do not query EF, authorize or calculate authoritative finance. JS is progressive enhancement with HTTP service layer/feature scripts. Separate public/owner/tenant/admin projections. Pending Approval shows account state/public capability, no protected data. Functional responsive design, no nonexistent Stitch tokens or gated correction/deduction/warning UI.

### B3. Backend architecture and module boundaries

Thin controllers bind contracts/translate results; services own invariants/permissions/transactions. Infrastructure owns EF mappings/scoped queries/repositories, Identity/delivery and media. Domain depends on neither MVC nor EF. Avoid generic CRUD/repositories hiding transaction semantics.

| Module | Boundary |
| --- | --- |
| Accounts | Identity/business state and assignment/approval/recovery; no owner passwords. |
| PropertyUnits | Facts/unit identity/minimal tenant association and owner/occupancy source. |
| Marketplace/Media | Discovery/listing eligibility/media lifecycle, no financial writes. |
| Inquiries | Participant threads/events; visibility affects new/reopen, not erasure. |
| Tenancies | Effective dates/Pending activation/close/reopen and shared listing transaction. |
| Billing | Posted immutable charges/authoritative projections used by all writers. |
| Payments | Claim target/review/allocation/receipt/collection identity/history/result transaction. |
| Advances | Separate serialized ledger logic, no automatic deposit settlement. |
| Maintenance | Authorized status/current state/history. |
| Reports | Read-only scoped aggregates, no second accounting writer. |
| Admin | Approved account/moderation/count commands and restricted histories. |

Cross-module writes share one context/transaction coordinator; no independently committed partial command. Recheck resource/account state inside sensitive operations. Confirmation state transition is distinct from rewriting already-confirmed financial facts.

### B4. API architecture and capability inventory

MVC actions sufficient for web/admin UI. JSON only for identified approved consumers/workflows, no assumed mobile/external app. Swagger/OpenAPI/Postman describe actual contracts, not extra features; version only for an approved compatibility need. No separate API app/server/data layer.

| Capability | Proposed queries/commands and constraints |
| --- | --- |
| Accounts | Register/login/logout/recovery/verified changes/approval/enable-disable; exact secure flows pending. |
| Discovery | GET list/detail with approved filters/bounded paging/public fields. |
| Properties/tenants | Owner records plus approved minimal lookup/create/associate; no global profile access. |
| Listings/media | Create/edit/publish/pause/close; upload/replace/remove/reorder/public image read. |
| Inquiries | Own read/create/post/close/eligible reopen; participant/availability/status checks. |
| Tenancies | Own read/create/activate/close/agreed reopen; no generic status update. |
| Bills | Own read/owner monthly post; agreed due-date change only after defined workflow. |
| Claims | Submit target/reference/amount; review/confirm/reject. Confirm never accepts replacement bill ID. |
| Receipts | Read confirmed historical view; no ordinary update/delete. |
| Advances | Own read/approved received/apply/refund; deduction TBD. |
| Maintenance | Own read/create/owner explicit transition/update. |
| Reports/history | Scoped approved projections/event categories only. |
| Admin | Explicit approval/status/hide/restore/count; additional permissions TBD. |
| Corrections | Explicit command if approved, never generic transaction PUT; active scope TBD. |

Each JSON contract must identify consumer/purpose, method/route/prefix, authentication/approval/authorization, DTOs/required fields, validation/responses/status/errors/business failures, page/filter/sort and concurrency/idempotency. Consistent documented error envelope; exact codes/messages per contract, not invented globally. MVC validation views/successful POST redirects; GET never mutates.

Input allowlists keep actors/owners/reviewers/roles/status/receipt/balance server-derived; cookie-auth writes use antiforgery. Financial request identity is actor+operation+scope+key; same valid retry returns stored result; conflicting key payload fails without another effect. Persist/authorize replay, not in-memory-only cache.

### B5. Database architecture and concrete concurrency proposal

No migrations. Complete original marketplace plus Identity/location/media/claim/history/snapshot/deduplication definitions/types/nullability/FKs/state/indexes/access before relational review. Exact correction/deduction rules precede active entities. OriginalTransactionId examples do not require a new generic Transaction table; choose traceable original-reference strategy against real entities.

```text
bill_total = SUM(posted bill_items.amount)
confirmed_paid = SUM(valid confirmed payment_allocations.amount)
prepaid_applied = SUM(prepaid_ledger.amount applied to bill)
outstanding = bill_total - confirmed_paid - prepaid_applied
prepaid_balance = received - applied - refunded
deposit_balance = received - refunded - approved deductions
```

Baseline formulas above do not yet include TBD correction effects. Pre-aggregate children before joins. No editable cached balance; claims/allocations don't independently add collections.

Propose explicit SQL Server transactions acquiring update/held locks on existing aggregate anchor rows before authoritative balance reads. Deterministic category order **Unit → Tenancy → Bill → Claim**, sorted by stable ID within category; acquire only needed anchors. Tenancy serializes ledger writers, Bill serializes bill effects, Unit serializes Active/publish/activation/reopen. Parameterized locking queries hold locks to commit; verify the strategy on SQL Server. Reviewed correction aggregates may extend it.

| Command | Atomic anchors/work |
| --- | --- |
| Active create/activation/reopen/publish | Unit/relevant tenancy; occupancy/listing state and defined events; Active transition closes Published listing. Pending treatment unresolved. |
| Monthly bill | Tenancy; bill/all lines/event, unique month guard. |
| Confirm | Tenancy → stored-target Bill → Claim; current Submitted/context/balance; full positive allocation, receipt/snapshots, review/status/history/result. |
| Reject | Relevant context/claim; reason/reviewer/time/rejection event, no allocation/receipt. |
| Prepaid apply | Tenancy → Bill; both sufficient balances/context; application/history/result. |
| Received/refund | Tenancy; relevant current ledger/invariant/event/result. |
| Approved corrective event | Defined affected anchors/original; authorization/direction/effect/approval/history/result; no TBD workflow implemented. |
| Moderation/account/repair | Target state plus durable event; lock/token protects old/new consistency. |

Commit only if bill/ledger aggregates remain nonnegative. Rowversion on an unmodified parent does not protect child-insert races. Optimistic alternative must update/validate the affected aggregate token for every writer; roll back stale writes/re-read/revalidate. Retry only safe idempotent commands, never blindly replay financial writes.

Persist key/actor/operation/scope/status/result/timestamps with scoped DB uniqueness. Define payload matching/replay authorization/failure/retry/retention before schema. Financial effect/state/history/receipt/result share a transaction; no file/network work inside it. Unique indexes alone prevent duplicates, not required receipt existence.

Indexes follow actual discovery/participant/report patterns; no every-column/geospatial indexing. Never Owner+Published or Tenant+Listing uniqueness. Keep Active-unit/Published-unit filtered indexes and allow historical overlap. Real ~50,000 table distribution/performance plan still required.

### B6. Authentication/authorization architecture

Central Identity+business approval/enabled+primary-role+resource/action policies. Configured standard Identity stores; no duplicate credential/Tenant model. One-primary-role invariant enforced by assignment/storage strategy even if Identity role tables enabled. Deliberate Identity key/BIGINT FK mapping. Explicit normalized-phone uniqueness, not assumed from defaults.

Pending login is separate from protected permissions. Existing sessions respect disable/approval and approved security-stamp policy. Secure cookies require local/hosted HTTPS; define local certificates rather than turning Secure off. No credential/token/OTP in view/log/history. Email/SMS delivery adapters use secret config with providers/security policy decided before real delivery, separate from notifications.

### B7. Infrastructure/deployment architecture

Local reproducible acceptance plus required hosted production. Choose provider/SQL/media under approved plan, no assumed Kubernetes/CDN/load balancer/alternative database. Hosted readiness: HTTPS/persistent cookie keys/secrets/private SQL/durable non-executable media/sanitized logs/controlled migrations/daily backup and restore evidence. Authentication delivery configured/tested locally and hosted under approved arrangements.

Define backup retention/database-active-media/config/key coverage/restore authority and removal versus backup bytes. Backups aren't historical-media UI; deleted files must not silently return on restoration. Bounded projections/pagination/query plans prevent N+1/unbounded reports. Dataset count isn't concurrency/SLA. Document load shape and operations owner, no inferred 24/7 support or formal RPO/RTO.

### B8. Proposed folder structure

Approved structural layout. The foundation now provides the application/test projects and module folders; product entities and workflows remain unimplemented:

```text
repository/
  [original source documents and Claude.md]
  docs/
    architecture.md
    [future reconciled requirements, ER/dictionary, HTTP contracts, setup/test plans]
  src/
    BashaHishab.Web/
      Controllers/ Contracts/ ViewModels/ Views/ Security/
      wwwroot/css/ wwwroot/js/services/ wwwroot/js/features/
    BashaHishab.Application/
      Accounts/ PropertyUnits/ Marketplace/ Inquiries/ Tenancies/
      Billing/ Payments/ Advances/ Maintenance/ Reports/ Administration/
      Abstractions/ Common/
    BashaHishab.Domain/
      [feature entities, invariant values and defined events]
    BashaHishab.Infrastructure/
      Persistence/ Identity/ AuthenticationDelivery/ Media/ Configuration/
  tests/
    BashaHishab.UnitTests/ BashaHishab.IntegrationTests/ BashaHishab.EndToEndTests/
    [approved workload/recovery verification]
  infrastructure/
    [approved local/hosted operational configuration]
```

Web → Application → Domain/abstractions; Infrastructure implements/mappings; Web composition registers dependencies. Domain has no EF/MVC. Project count reviewable; API responsibility in Web, no separate app. Media outside executable/source folders.

### B9. Testing requirements and architecture

Foundation build, boundary and MVC-host smoke checks now exist. They do not demonstrate business behavior, SQL integrity or end-to-end acceptance. Required future evidence:

| Layer | Verification |
| --- | --- |
| Domain/services | Amount/ledger rules, approval/action rights, overdue/payment independence, immutable originals, explicit lifecycle/no automatic settlement/proration/fees. |
| SQL Server | Real constraints/filtered indexes/FKs/phone-email rules, target/context, exactly-one receipt, atomic history/status, restrictive deletion and accurate joins. No in-memory substitute. |
| Concurrency/retry | Active create/activation/reopen versus publish; confirmation/prepaid/refund; one key one result/effect, rollback/replay/payload conflict and nonnegative aggregates. |
| Security/Identity | Identifier login/Pending gating/approval/disable sessions/verified credential policy, IDOR/CSRF/encoding/public-private separation. |
| Marketplace | Filters/media type-size-count/order/permanent deletion/failure; repeated threads/hidden Open posts/Closed no-post/eligible reopen/disabled participants. |
| History/receipts | Actors/category permissions/retention, closure/reopen/moderation/account records, posted-line protection and stable snapshots after names/labels change; no deleted-media history. |
| Reports | Confirmation-month/timezone/prepaid once/deposit classification and approved refund/correction treatment. |
| End-to-end/research | AC01–AC15 amended; five tenants/two owners; Pending/activation conflicts/mobile/empty states; 20 interviews/10 tenants with approved other roles/evidence. |
| Hosting/load/recovery | Clean local/hosted setup/HTTPS/secrets/storage/daily schedule and actual restore; deletion policy; approved ~50,000 workload/index/pagination verification. |

DB numerical oracle: bill 17,200; pending 10,000 leaves 17,200/no receipt; confirmed 10,000 leaves 7,200; prepaid application 2,000 leaves outstanding 5,200/prepaid 1,000/deposit 15,000; later confirmed 5,200 pays bill without changing ledgers. Collections separately count prepaid at confirmation, not application.

Amend acceptance criteria for identity/approval, Pending activation uniqueness, media/search, independent overdue, inquiry reopening, historical snapshots, collection dates/deduplication and hosted recovery. Correction/deduction tests await approved rules; don't fabricate actors/effects.

## C. Items requiring clarification and comparison

### C1. Resolution register

| ID | Resolved | Remaining gate |
| --- | --- | --- |
| C01 | Identity, identifiers, recovery/change/cookie principles. | Exact normalization/policy/provider/key mapping. |
| C02 | Three single primary roles, flat-owner merge. | **Role changes TBD**, explicitly retained. |
| C03 | Explicit Admin policies/original scope/approval. | **Additional Admin permissions TBD**; bracketed CRUD/finance/settings not grants. |
| C04 | Immutable linked adjustment/reversal/actor/reason/direction/audit. | **P0 actors/approval/effects TBD**, scope/eligible originals/partial-multiple/reverse-reversal/report treatment. |
| C05 | Move-out-only/no automatic legal settlement principles. | **P0 deductions TBD**; inclusion/context/actor/approval/effect not selected. |
| C06 | Registration/login Pending Approval, tenant creation/global minimal lookup/association, tenant-owned credentials. | Secure owner-created credential flow, result fields, precise non-tenant cash permissions. |
| C07 | **Pending → Active → Closed**, one Active/unit, historical overlap, no automatic proration/fees/settlement, agreed reopening. | Activation mechanism/operator/retry; Pending cancellation/multiplicity/billing/listing; agreements, post-closure matrix and conditional warnings. |
| C08 | Multiple independent threads/lifecycle/hidden/disabled/reopen. | Availability predicate; existing Open posting on other unavailable states and visibility matrix. |
| C09 | No P0 notifications, P1 deferred. | Recovery delivery separately required; C07 warning not a promotion. |
| C10 | MVC sufficient, consumer-driven JSON/no separate API. | Per-consumer contracts/versioning need. |
| C11 | Actual JPEG/PNG/four/4 MB/order/public/permanent removal. | Image association/count scope, bytes, failure and backup-purge policy. |
| C12 | Explicit location/public facts/filters/no Stitch/maps. | Availability/source mapping/type vocabulary/size unit/For Whom cardinality. |
| C13 | Concept terms not extra entities/two ledgers/single account. | Configured Identity/primary-role/key mapping; source reconciliation. |
| C14 | Cash target persisted/full single bill/current revalidation/no excess conversion. | Non-cash contract and explicit blocked/stale-claim resolution. |
| C15 | Stack/local+production/~50,000/browsers/daily backups. | Provider/retention/coverage/RPO-RTO/load target if required. |
| C16 | Confirmation month/prepaid once/no accounting classification. | Business timezone/deposit/refund/correction treatment/recorded-confirmed-time mapping. |
| C17 | Team 3–5/9-week reference/5+2 acceptance/20 research including 10 tenants. | Remaining participant roles/work-research-evidence plans. |
| C18 | Category histories/lifetime retention/actor protection/snapshots. | Exact visible/internal event matrix/final receipt fields/clock-driven overdue-event policy. |

### C2. Interactions and architectural risks

| Issue | Required handling |
| --- | --- |
| Templates mistaken for approval | Preserve four explicit TBDs; no unapproved Admin/role/correction/deduction logic. |
| Pending treated as reservation/Active | Occupancy rule resolved: one Active/unit. Define activation/listing predicates without inventing Pending priority/billing/scheduler. |
| Availability contradicts occupancy | Explicit value must respect original Published/vacant rule; define source/date/predicate. |
| Auth recovery versus notifications | Required email/SMS auth delivery is distinct; choose provider/policy/cost, no Notification table inferred. |
| Cross-owner warning/privacy | No defined payout/status disclosure. Global lookup is minimum-field association, not financial/profile exposure. |
| Immutable finance versus agreed date change | Defined event/current-value workflow needed, no generic bill-date edit. |
| Clock-derived state/history | Passage of time can cause overdue, not a user event. Define recording without fake actor or inferred scheduler. |
| Identity key/role mismatch | One account, deliberate framework/FK/one-primary-role design, no duplicate password stores. |
| Concurrent/retried financial writers | Shared anchor order/current reads/invariant/atomic history-result and persistent uniqueness; transactions alone insufficient. |
| Undesigned correction effects | Shared formula/report changes only after approved effects, original receipt unchanged. |
| Duplicate listing/property fields | Source/snapshot/edit rules prevent stale ownership/location/rent/availability/media limits. |
| Mutable joins/cascading actors | Snapshots/restrictive links preserve historical identity. |
| Join amplification/unbounded results | Pre-aggregation/paging/query-pattern indexing and real workload tests. |
| Media delete/backup/file-DB failure | Explicit cleanup/restore policy, no assumed file/database atomicity. |
| Production treated as demo | Hosted plan/recovery/load/delivery readiness, not local-only config. |

### C3. Database and API gaps before implementation

Complete four marketplace ER/dictionaries with PK/FK/cardinality/types/nullability/defaults/status/ownership/indexes/history; revised Identity/key/identifier/business-state model; Pending lifecycle/activation; explicit public field and media mapping; cash TargetBill/review/ConfirmationNote/receipt snapshots; scoped history target/access design; persistent deduplication/lock/replay strategy; exact delete/date/state matrix. No unchecked arbitrary target IDs in generic audit records.

Correction/deduction active entities/commands remain gated on exact scope/authority/effect. P1 model absence is not a P0 defect; no speculative meter/appointment/saved/report/notification/settlement schema. Image ordering/search are explicit P0 and cannot be deferred as old P1.

Every JSON endpoint needs an approved consumer and full contract. Owner-created credentials, tenant lookup fields, activation/agreement/post-closure operations, stale-claim resolution and extra Admin/correction permissions cannot be invented during endpoint implementation. No payment gateway callback or unapproved mobile consumer.

### C4. Source reconciliation and review gate

| Source | Controlled revisions required |
| --- | --- |
| PRD | Identity/phone-email/recovery/approval; Pending and retained Active uniqueness/overlap; P0 media/search/history/claim intent; collection period; production/scalability/backups; team/research versus acceptance population; no Stitch; auth delivery versus notifications. |
| DB | Identity/key/identifier/state redesign; four entities/fields/media/TargetBill; Pending/filtered Active index; scoped histories/snapshots/moderation/deduplication, complete FK/date/locks; revised interview minimum. |
| Proposal | Three primary roles/flat-owner concept, limited Admin/actual Identity persistence mapping, no separate API/Notification requirement, revised production/team/research/evidence. |
| Work/research/evidence | Team 3–5; nine-week reference; five tenants/two owners acceptance; 20 interviews including 10 tenants/approved remaining roles. No new product features/research entities. |

This document records source amendments, not a completed rewrite of their originals. Review remaining choices and final relational/contract/event-access/receipt/locking/deployment specifications before migrations.

**Architecture is approved and structural foundation is authorized.** Remaining decision and relational review gates apply before affected business features or migrations. See foundation.md for the implemented foundation scope and testing.md for verification boundaries.
