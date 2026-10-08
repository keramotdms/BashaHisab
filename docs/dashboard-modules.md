# Dashboard modules by role

## Subsequent implementation — 6 October 2026

The previously waiting modules below now have actual scoped services and screens, documented in [rental modules](rental-modules.md). Landlord navigation includes Tenancies, Tenant association, Bills, Payment review, Ledgers through tenancy details, Maintenance, Inquiry inbox, Collections and Payout warnings. Tenant navigation includes My tenancy, My bills, Payments/receipts, balances through tenancy details, My maintenance and My inquiries. Admin retains governance plus the explicit Landlord-submitted payment-review exception, payout warnings and blocked/authorized role changes. Dashboard amounts/counts come from real authorized records. The tables below describe the earlier dashboard-separation increment rather than current implementation status.

The approved roles are Landlord, Tenant and Admin. Flat Owner uses the Landlord role. No Property Manager, finance operator or additional role is introduced. Business modules differ by purpose and data ownership; shared account security remains a utility outside the business module groups.

## Implemented dashboard boundaries

| Role | Dashboard purpose | Active modules | Data boundary |
| --- | --- | --- | --- |
| Landlord | Manage owned property inventory and advertisements | Properties & units; Draft preparation; listing publication/lifecycle; listing images | Own properties, units and listings only; property/Draft/listing totals and record shortcuts come from existing owner-scoped services |
| Tenant | Find an available rental | Rental discovery/search; public listing details | Approved public listing projection; no owner portfolio, Admin metrics or assumed tenancy/balance data |
| Admin | Govern accounts and listing visibility | System overview; account approval/enable/disable; metadata review and Hide/Restore moderation | Explicit existing Admin policies; aggregate record counts and approved administrative projections, not owner CRUD or private financial/inquiry access |

`/dashboard` dispatches to the role-specific workspace. Approved Admins reach `/admin/overview`, which already has its own controller, projection and view. Landlord and Tenant have separate Blazor components, `LandlordDashboard.razor` and `TenantDashboard.razor`. `EverydayDashboard.razor` selects components with existing permissions; it does not fall through to Tenant content for an unknown or unauthorized role.

The sidebar groups match these boundaries. Find a rental is the Tenant's business navigation item; public browsing remains available through the shared public header for everyone. Admin sees governance, not property management. Landlord sees owned inventory and listings, not global account management.

## Confirmed product modules awaiting implementation

These are PRD-backed modules, not live links, new endpoints, fabricated widgets or completed workflows.

| Landlord module | Tenant counterpart | Confirmed ownership/purpose | Implementation gate |
| --- | --- | --- | --- |
| Tenancies & tenant association | My tenancy | Owner manages their unit/tenancy relationship; Tenant reads their own rental context | Initial credentials, global lookup/privacy, state permissions and role-change access where affected |
| Monthly billing | My bills & outstanding amount | Landlord issues itemized bills; Tenant sees their own obligations | Implement approved billing services; resolve Pending/Closed writes |
| Payment review & receipts | Payment submissions & receipts | Landlord reviews permitted claims; Tenant submits against own selected bill and reads confirmed receipts | Approved actor/reviewer rules, serialized confirmation, immutable receipts; unresolved lifecycle permissions |
| Prepaid rent & deposit ledgers | My prepaid/deposit balances | Landlord performs approved ledger operations; Tenant views their own separate balances | Implement real financial writers; resolve Pending/Closed operations; no deductions/corrections in P0 |
| Maintenance management | My maintenance requests | Tenant reports an issue; relevant Landlord updates the approved statuses with history | Implement real workflows; resolve Pending/Closed permissions |
| Listing inquiry inbox | My inquiries | Owner handles threads on their listings; Tenant participates only in their own threads | Resolve unavailable-listing posting and role-change access |
| Rental operations overview / monthly collections | My balance & activity | Owner sees actual occupancy, bills due, confirmed collections and open requests; Tenant sees only own figures/activity | Real data/services first; no mock metrics or historical timestamps presented as complete activity |

The counterparts are intentionally different experiences over a shared business record. A Tenant does not receive Landlord confirmation/billing permissions; a Landlord does not receive unrestricted Tenant profile access. The narrow approved Admin review exception for Landlord-submitted payments is not a general Admin financial dashboard or finance-management module.

## Shared account utilities and special states

- Login/logout, account approval/access status and password management are necessary shared utilities. Sharing these does not make the business dashboards identical.
- Pending Approval is an account state, not a new role. Its dashboard shows approval information and public discovery, with no protected module counts or actions.
- Disabled, anonymous or invalid actors cannot access protected dashboard routes. Existing server policies and resource authorization remain authoritative independently of navigation.
- Self-service deletion is newly scoped, not active. Its Admin-review/blocker decisions remain in `account-deletion-scope.md`; request submission needs its schema/product decisions before activation.

## Excluded dashboard modules

Do not introduce generic CRM, staff management, accounting/tax, payment gateways, maps, documents, booking, appointments, settings administration, user impersonation, notification centers, charts, saved listings or correction/deduction modules as part of this separation. P1 capabilities remain deferred and unresolved payout warnings are not a live module. There is no dashboard for an unapproved Property Manager role.

Sources: PRD F01–F12 and main screens; approved schema and its six workflow gates; existing authentication, Admin accounts/system overview/moderation and owner property/listing documentation. No schema, backend business service, authorization policy or migration changed.

Verification: build completed with no warnings/errors; formatting, structure and JavaScript checks passed. 423 tests passed and four opt-in live-SQL tests skipped. Added rendering checks verify that Landlord portfolio, Tenant discovery and Admin overview do not appear in another role's business dashboard, disabled actors have no business modules, and Tenant discovery navigation is separate from owner/Admin navigation.
