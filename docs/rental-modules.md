# Confirmed role modules

This increment uses the existing MVC + static Blazor layout, Application contracts/validation, EF Core/Identity infrastructure and InitialSchema. It adds executable services and browser screens, not a separate API application. No schema or migration changes were made.

## Confirmed decision amendment

The user's subsequent answers resolve schema review BR01–BR06 for the workflows below. This amendment supersedes the older unresolved register for those workflows; it does not change the persistence model.

- **BR01:** Landlords create Tenant accounts without passwords. Tenant setup uses an email invitation and Identity's time-limited, single-use password-reset mechanism. Provider integration is pending. No email/provider means the invitation remains pending; no setup token is generated or exposed to a Landlord, response or log. Email remains optional in the account model. A Tenant without email cannot receive this email setup invitation. Initial credentials do not bypass approval/enabled checks.
- **BR02:** Tenant search accepts name, phone and email. Only name, masked phone/email and association ID are returned. Phone/email matching is exact after normalization; name matching uses a parameterized Contains query. Pending Approval Tenants may be associated; disabled accounts cannot be associated. Duplicate identifiers are rejected without modifying existing credentials.
- **BR03:** Pending and Closed tenancies permit historical reads, not new bills, payments/reviews, prepaid applications/receipts or maintenance operations. Closed has exactly one write exception: approved prepaid/deposit refunds. The latest explicit statement that no other Closed writes are allowed supersedes the earlier reopening authorization. No tenancy-reopening endpoint is exposed, and validation rejects reopening. Pending cancellation and owner activation remain implemented; future tenancies cannot activate before their effective date or displace an existing Active tenancy.
- **BR04:** Existing Open inquiries remain usable by eligible current participants while their listing is Hidden, Paused, Closed, unavailable, occupied or future-dated. New/reopened threads require current public eligibility. Listing state appears in the inquiry context. Account disablement blocks participation without deleting history or closing the thread.
- **BR05:** Current role plus current ownership/association controls access. Former role alone grants nothing. Admin Landlord↔Tenant changes require reason, approval within the workflow, history and security-stamp invalidation. Confirmed blockers: Pending/Active tenancies; outstanding bills; pending payment submissions; positive prepaid/deposit balances; owned properties/units/listings; Open inquiries. Any blocker rejects the change.
- **BR06:** A Closed tenancy with a positive remaining refundable prepaid or deposit balance has `Refund/Payout Pending.` The warning shows remaining amounts, property/unit/tenancy and closure context. Partial refunds keep it active. Both balances must reach zero to clear it. Only Admin and the relevant Landlord can see it; Tenants cannot. It is a projection of real ledger records, not a notification or fabricated payout obligation.

## Modules and permissions

| Module | Landlord | Tenant | Admin |
| --- | --- | --- | --- |
| Tenant identification/setup | Masked search, create passwordless Tenant, associate with owned unit, request configured invitation delivery | Complete own secure setup link | Existing account approval/enabled controls |
| Tenancies | Create for owned unit, inspect owned history, activate Pending, cancel Pending, close Active | Own tenancy/history read | No new general tenancy CRUD |
| Billing | Create itemized monthly bills on Active tenancies; own bill/history read | Own bill/outstanding/history read | No new billing authority |
| Payments/receipts | Submit against own tenancy/bill; review Tenant submissions; no self-review | Submit own bill-targeted payments; own confirmed receipts | Narrow review/receipt exception for Landlord-submitted payments |
| Prepaid/deposit | Receive/apply/refund according to separate ledger rules; Closed refunds only | Own balance/entries read | No new general ledger writer |
| Maintenance | Own Active requests: Open → In Progress → Resolved | Open request on own Active tenancy, own history read | No new maintenance authority |
| Inquiries | Own listing threads; eligible replies and close/reopen | Own threads; eligible create/reply/close/reopen | No private inquiry inbox |
| Collections | Own monthly gross confirmations/prepaid received; separate refunds and deposits | No owner report | No new financial report |
| Payout warnings | Own Closed tenancies only | Denied | Approved warnings only |
| Role changes | No self-service role changes | No self-service role changes | Explicit validated role-change command |

Existing property/unit, Draft/publication/pause/close/images, public search, account approval/enable/disable, listing moderation and Admin count modules remain in place. Owner/Tenant dashboards now use real scoped balances, Active tenancy and open-maintenance counts. No fictional figures or unrelated modules are added.

## Browser contracts

All protected MVC writes use the global antiforgery filter. GETs do not mutate data. Business policies require current Approved + Enabled accounts; services repeat resource and actor validation. Private responses are not cached. Invalid forms produce sanitized validation responses; hidden foreign records return no data. No JSON consumer or API version was invented.

| Routes | Purpose |
| --- | --- |
| `/tenancies`, `/tenancies/{id}` | Scoped list and details/history |
| `/tenancies/create/{unitId}` GET/POST; `/tenancies/{id}/transition` POST | Owned-unit creation; activate/cancel/close commands with version |
| `/owner/tenants` GET; `/owner/tenants/create` GET/POST; invitation POST | Masked lookup, passwordless creation and guarded delivery |
| `/account/tenant-setup` GET/POST | Secure recipient setup; no Landlord credential access |
| `/bills`, `/bills/{id}`, `/bills/create/{tenancyId}` GET/POST | Bill queries and explicit creation |
| `/payments`, `/payments/submit/{billId}` GET/POST, `/payments/{id}/review` POST, `/payments/{id}/receipt` | Submission, review and immutable receipt |
| `/ledgers/{tenancyId}` GET; `/ledgers/{tenancyId}/prepaid`, `/deposit` POST | Separate balances/entries and financial commands |
| `/maintenance`, `/maintenance/{id}`, `/maintenance/open/{tenancyId}` GET/POST, transition POST | Scoped maintenance commands/history |
| `/inquiries`, `/inquiries/{id}`, `/inquiries/create/{listingId}` GET/POST, post/transition POST | Participant-only independent threads |
| `/agreements/tenancy/{tenancyId}` GET; create/accept POST | Active bill due-date agreements; separate acceptance by both parties |
| `/owner/collections`, `/payout-warnings` | Read-only approved reports |
| `/admin/accounts/{id}/role-change` POST | Admin-only dependency-checked role change |

Lists/messages/ledger entries use bounded 25-record pages with navigation. Details expose bounded business-history projections, preserving all events in storage. Inquiry create/post actions have per-actor fixed-window rate limiting (default 60/minute); this is a configurable technical abuse-control limit, not a new messaging feature.

## Financial integrity and concurrency

All financial writers share authoritative validation, balances and persistent command identity. SQL Server transactions acquire stable account and aggregate locks before decisions: account → unit → tenancy → bill (when applicable) → payment, then financial command identity. Writers re-read balances inside the transaction and reject stale versions, mismatched contexts, invalid states, self-review, nonpositive/over-allocating amounts and negative ledger effects. They do not blindly retry.

Confirmation atomically writes the allocation, exactly one receipt, reviewed status/note, bill/financial history and command result. Failure rolls back all effects. Every method retains its submitted target bill. Receipts preserve approved tenant/landlord/property/unit/bill-description/month labels and financial presentation; later profile changes do not refresh snapshots. There are no generic transaction updates or P0 corrections/deductions.

Successful-command deduplication is persisted using actor + operation + UUID, scoped tenancy and canonical request fingerprint. Same identity/payload returns the prior result; changed payload conflicts. No in-memory financial deduplication or fake database behavior is used.

Written due-date changes store agreement text and independent party acceptances. The due date changes only after both parties accept the same still-valid proposal. Lifecycle closure never settles balances or pending claims. Monthly collections use confirmation time/RecordedAt and Asia/Dhaka half-open calendar boundaries; prepaid allocation does not count as another collection. Refunds and deposits appear separately.

## Invitation configuration

`ITenantInvitationDelivery` is the provider boundary. Its default implementation is unconfigured and sends nothing. An approved provider must implement/register this interface and supply a trusted HTTPS `TenantInvitations:PublicOrigin`. There is intentionally no console-mail provider, token-preview UI or hardcoded provider. Configuring PublicOrigin alone does not enable delivery. Framework token expiry uses the existing Identity token policy. The setup response uses `Referrer-Policy: no-referrer` and never returns passwords.

## Acceptance-account setup

`initialize-demo-accounts` is a separate, explicit Development-only operator command. It does not run at startup or create an Admin. Configure an existing Approved/Enabled approving Admin, operator attribution and at least five Tenant/two Landlord entries through user secrets. Every entry supplies name, international phone, optional email, primary role (`tenant`/`landlord`) and a secret password. Identity enforces the existing password rules. The transaction approves/enables accounts and records DemoCreated, RoleAssigned and Approved events. Duplicate identifiers or any failed entry roll back the entire batch; existing users are never overwritten.

Configuration keys: `DemoFixtures:AdminUserId`, `DemoFixtures:OperatorIdentifier`, and `DemoFixtures:Accounts:0:FullName`, `PhoneNumber`, `Email`, `Role`, `Password` (repeat indices 0–6 or more). Use local secret configuration; do not commit fixture credentials or put passwords in command arguments. This command has not been executed automatically.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
.\scripts\dotnet.ps1 run --project src\BashaHishab.Web --configuration Release --no-launch-profile '--' initialize-demo-accounts --help
# After the local secrets above have been configured and reviewed:
.\scripts\dotnet.ps1 run --project src\BashaHishab.Web --configuration Release --no-launch-profile '--' initialize-demo-accounts
```

## Remaining gates

- Actual invitation email delivery requires the approved provider integration. The abstraction is implemented; sending is not represented as completed.
- Self-service account deletion is new scope requiring the product decisions and schema review in `account-deletion-scope.md`. No deletion requests, migrations or destructive operations were added.
- Hosted operations and recovery delivery/provider policies remain their separate configuration work. P1 notifications, meters/rates, appointments, saved listings, printable settlement, P0 corrections and deductions remain excluded.

## Verification

Final result: 286 unit + 189 integration tests pass; two separate older opt-in tests remain skipped. Structure/configuration, formatting, JavaScript syntax and Release build pass with zero warnings/errors. Eleven new live-SQL tests plus two existing live catalog/constraint tests passed against LocalDB. The Development fixture command help path was verified without creating accounts. Full browser EndToEnd tests are not yet present. Detailed evidence is in `database/verification.md`.

Unit tests cover input/state/privacy/role/money/idempotency rules; MVC integration tests cover policy routes, antiforgery, safe setup boundaries and navigation. Opt-in real LocalDB tests use the production services, actual Identity cookies and isolated fixture rows, followed by scoped cleanup. They verify concurrent confirmation, replay/mismatched payload, immutable receipt labels, injected receipt-write rollback, Closed partial/full refunds and private warnings, inquiry continuity, maintenance events, due-date acceptance, real MVC GET/POST and role blockers/history. No replacement authentication handler or fake persistence is used. Run `scripts/check.ps1` for standard checks and use `BASHAHISHAB_SQL_VERIFICATION_CONNECTION` for these live tests against an explicitly designated `_Development` database.


