# Production frontend coverage and release boundary

11 October 2026. This inventory describes the live MVC/static Blazor frontend. `/design` remains a separate fictional visual preview.

## Existing service-backed coverage

| Domain | Production screens and commands |
| --- | --- |
| Public website | Home, information/policy pages, published listing browse/filter/pagination, rental details and public images |
| Account | Login, Tenant/Landlord registration, status, logout, password change and secure tenant invitation setup |
| Administration | Account list/details/history, approval, enable/disable, dependency-checked role change, system counts, listing review and Hide/Restore history |
| Inventory | Owner property list/create, owned unit list/create |
| Listing offers | Owner listing states, Draft list/create/details/edit, publication, pause/close, image upload/replace/remove/order |
| Rental relationship | Owner tenant search/create/invitation status, tenancy create/list/details, existing Pending activation/cancellation and Active closure, bilateral written due-date agreements |
| Billing/payment | Bills list/details/itemized creation, bill-targeted payment submission/review, immutable receipt display/print |
| Prepaid/deposit | Tenancy-scoped histories and authorized entry forms, prepaid bill application, Closed-tenancy refund exception |
| Communication | Inquiry creation/list/details/replies/close/reopen with existing eligibility and participant authorization |
| Maintenance | Request creation/list/details and existing authorized lifecycle actions/history |
| Operational finance | Monthly collections and scoped refundable-balance payout warnings |

All commands use existing controller/service authorization and database persistence. New frontend feedback does not change eligibility, amounts, transitions, identity verification or permissions. Confirmation dialogs and browser validation do not substitute for server validation.

## Added interaction coverage

Real forms now have submission feedback, duplicate-click protection and the applicable review prompts. Draft availability/audience, payment review notes, reporting month, prepaid bill references and image ordering have browser feedback matching existing rules. Password visibility is optional and passwords are never stored in browser storage. Dirty property/unit/draft forms warn before leaving. This warning does not autosave or recover discarded content.

Public photos can be enlarged with accessible buttons, keyboard navigation and native dialog closure. Missing files retain fallback handling. File previews are local object URLs and are not uploaded until the native form is submitted. Receipt printing uses existing historical values; it does not create a settlement/export model.

## Approved target features requiring backend implementation

| Target frontend | Required service/domain foundation |
| --- | --- |
| Additional capability requests, staff permissions and historical entitlement screens | Normalized capability assignments, permission grants and removal policies |
| Phone/contact verification and identity/ownership evidence review | Configured delivery, actual verification state, private evidence storage/access auditing and review services |
| Floor inventory, structured amenities and richer search | Approved normalized inventory mappings, additive migrations and authoritative query contracts |
| Both-party tenancy confirmation, notice, renewal, handover and Coming Soon offers | Reservation concurrency, tenancy lifecycle services and derived availability |
| Saved listings/searches and notifications | Persistent preferences, matching, transactional events/outbox and actual delivery/read state |
| Listing reports and internal risk queues | Report/flag persistence, scoped review policies and audit |
| Admin-reviewed account deletion requests | Dependency checks, request lifecycle and history-preserving closure service |

These are not complete production functionality. Their preview screens must not submit fictional results or masquerade as successful operations. Existing policies are preserved until a verified normalized backend replaces them.

## Remaining release verification

- Authenticated desktop/mobile walkthrough with real authorized accounts, including rejected/stale commands, navigation and accessibility.
- Opt-in real SQL tests and transaction/concurrency verification; the default test run skips these.
- Browser interaction tests for dialogs, upload previews, unsaved changes and printing. Razor/HTTP tests and JavaScript syntax checks alone do not verify these interactions.
- Selected/configured communication providers and the operational policy gates in `normalization-implementation-plan.md`.

Completion of the entire approved production frontend cannot be claimed until the target dependencies and release verification above are complete.
