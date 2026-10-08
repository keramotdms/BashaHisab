# Admin accounts: listing, approval and enable/disable

Implemented on 5 October 2026 from PRD F01/section 3, the approved approval/status amendments, the schema Identity/history/moderation sections, and the existing Identity integration. This feature uses the approved Accounts/Administration module boundaries. No schema change, migration, SQL installation, database environment change, fake persistence or unrelated business workflow was introduced.

## Confirmed behavior

- Only an authenticated, currently Approved and Enabled Admin may list/review accounts, view their lifecycle history, approve an account/assigned role, or enable/disable it. Controller policy and service validation both enforce this. Pending Admins and ordinary Landlords/Tenants cannot use these operations.
- Approval changes PendingApproval to Approved for the currently assigned primary role. The Admin reviews that role on the detail page; the command cannot supply a replacement role, credentials or arbitrary account fields. Approval preserves IsEnabled. Existing approval is a conflict, not a second approval event.
- Enable/disable changes only IsEnabled and preserves approval and role. Both actions require a nonblank reason of at most 500 characters. Enabling a PendingApproval account does not approve it; disabling an Approved account does not remove its approval or history.
- Approved, Enabled and Disabled each create a new AccountLifecycleEvent with affected account, Admin actor, UTC timestamp, source and previous/new role/approval/enabled values. Enable/disable preserve the supplied reason. Required events are appended; existing history is never edited or deleted.
- Enable/disable also append the account-targeted ModerationEvent required by schema section 20: Enable/Disable, Admin actor, reason, timestamp and previous/new enabled state. Both categories commit with the user change and remain immutable; approval creates no moderation event. The account detail screen shows lifecycle history, without adding a global moderation viewer.
- Every successful transition regenerates the target's security stamp through UserManager.UpdateSecurityStampAsync. The existing per-request cookie validator rejects prior sessions. The affected user must sign in again; a disabling Admin acting on their own account is signed out immediately after the committed operation. No additional self-target or last-Admin restriction is inferred.
- Account approval does not create credentials or resolve landlord-created onboarding. Listing is an Admin account-management view; it does not implement global Landlord tenant lookup or disclose tenancy/financial information.

## Services and persistence

Application.Administration contains explicit list/history/approval/enable-state requests, minimal response projections, result classifications, IAccountAdministrationService and the pure IAccountAdministrationValidationService. The validator returns a transition plan and the required lifecycle/moderation event data; it does not claim persistence succeeded. It validates permission, target identity, known state, required review stamp, valid transition, reason and bounded queries.

Infrastructure.Identity.AccountAdministrationService is the real EF/Identity adapter. It derives the actor from IAuthenticatedUserContext. Writes start an explicit Serializable transaction, re-read actor/target state without request-local tracking, revalidate the Admin's security stamp/session against fresh storage inside that transaction, check the displayed concurrency stamp and produce the approved transition plan. It then uses the framework user update/security-stamp mechanism, adds the lifecycle event and commits. Failed validation/concurrency or history writes cannot commit an independent account/status/stamp change. Unexpected persistence failures use the existing sanitized exception handler. There is no blind retry.

The existing Identity ConcurrencyStamp guards target updates, and the posted expected stamp guards what the Admin actually reviewed, including the role. Detail fields and that stamp are projected together in one read. Serializable reads retain authorization/state consistency through commit. Actual SQL lock plans, contention, conversion deadlocks, transaction rollback and ambiguous connection/commit failure remain live verification work. Ordered account reads reduce ordering variation but are not a claim of guaranteed deadlock avoidance. DB deadlock/storage exceptions roll back and use the sanitized error handler; they are not retried as successful commands.

Framework references: [EF Core concurrency](https://learn.microsoft.com/en-us/ef/core/saving/concurrency), [EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions), and [Identity UserManager/security stamps](https://github.com/dotnet/aspnetcore/blob/main/src/Identity/Extensions.Core/src/UserManager.cs). The installed framework and live integration tests remain the authority for actual runtime behavior.

Read queries use AsNoTracking, minimal projections and deterministic pagination (accounts by Id; history by descending OccurredAt then Id). Defaults are page 1 / 25 items; maximum page size 100 and valid int offsets are technical query bounds, not a limit on account count. Filters are role, approval and enabled state. No general tenant search, arbitrary sort, full profile CRUD or universal audit viewer is added.

Account listing/details expose Id, FullName, optional Email, PhoneNumber, PrimaryRole, ApprovalStatus, IsEnabled and CreatedAt. ConcurrencyStamp is included only on the review form. Password hashes, security stamps, recovery tokens, lockout counters, private tenancy/financial data and stored framework claims are not returned. Lifecycle records are Admin-only and paginated; actor/source/reference fields preserve attribution without dynamically replacing historical values.

## MVC contract and screens

Navigation update (6 October 2026): the shared layout exposes Admin overview, Manage accounts and Moderate listings links only when the current authenticated actor has the corresponding existing permission. The account list explains the approval/enable/disable workflow and labels its detail link "Review / moderate account". Existing detail forms perform reasoned enable/disable; no account pause/close state, new permission, mutation on the read-only overview or database change was introduced.

Consumer: the existing same-origin MVC browser. Shared architecture requires no separate API deployment or JSON endpoint for these screens.

| Method / route | Request and result |
| --- | --- |
| GET /admin/accounts | Optional Page, PageSize, Role, Approval, Enabled; protected filtered/paginated account list. Invalid query: 400. |
| GET /admin/accounts/{id} | Protected account/assigned-role review, action forms and initial lifecycle history page. Missing account: 404. |
| GET /admin/accounts/{id}/history | Optional Page/PageSize; protected paginated immutable event view. |
| POST /admin/accounts/{id}/approve | ExpectedConcurrencyStamp; approves the persisted account and role together. |
| POST /admin/accounts/{id}/enable | ExpectedConcurrencyStamp and required Reason ≤500. |
| POST /admin/accounts/{id}/disable | ExpectedConcurrencyStamp and required Reason ≤500. |

All routes require Admin.AccountAdministration; POST commands require the globally registered antiforgery check and use the route ID as the target. Anonymous requests challenge to login; signed-in unauthorized requests use the Identity access-denied flow. Validation failures return the review form with HTTP 400; stale/already-completed transitions return HTTP 409 and require review/refresh. Successful commands redirect to the detail page, except invalidation of the acting Admin's own session, which clears its cookie and redirects to login. GET cannot execute commands. No POST accepts actor IDs, new roles, credentials or arbitrary state values.

Razor screens provide account filters/paging, read-only account fields, explicit approval of the displayed role, enable/disable with a reason and chronological paginated history. Account-status navigation links approved Admins to the list. Account responses are no-store; text and reasons are Razor encoded. No destructive/delete, role-change, impersonation or financial administration UI is included.

## Database and verification status

Existing AspNetUsers fields/concurrency tokens, account_lifecycle_history and account-targeted moderation_history support this feature. The InitialSchema migration is unchanged; no empty migration was generated. Offline migration/model consistency checks continue to run. No migration has been applied and no live database verification is claimed.

Unit tests cover approved/enabled Admin authorization, role/state independence, approval/event contents, UTC attribution, both enable/disable reasons and their exact bound, stale/missing review stamps, repeated operations, invalid target/state, query bounds and safe contracts. Offline integration tests cover dependency registration, anonymous route challenges, POST-only commands, authorization metadata and global antiforgery configuration, using real EF/Identity registrations without opening a connection. No fake store or successful simulated persistence is used. Razor compilation is covered by the Release build; authenticated browser acceptance remains pending.

Final checks on 5 October 2026: locked restore, structure/configuration, Release build (zero warnings/errors), formatting and JavaScript syntax passed. Tests: 98 unit and 44 integration passed (142 total); two live-SQL tests skipped. The end-to-end project remains empty. Event tests cover both required lifecycle and account moderation shapes, without claiming database insertion or rollback was exercised.

Live verification must exercise:

1. Real Admin login, account list/detail projections and filters/pagination.
2. Pending approval preserves enabled state and records exactly one account+role approval event.
3. Both enable/disable reasons and exactly one new event in each lifecycle/moderation category persist per action; old history remains unchanged.
4. Existing target cookies are rejected after each committed stamp change; re-enable does not revive old cookies. Self-disable clears the current session.
5. Stale/repeated/concurrent commands cannot duplicate events or silently overwrite reviewed role/state.
6. History-write or user-update failures roll back state and security stamp together.
7. A concurrent Admin disable/role/security change cannot bypass in-transaction authorization; unauthorized users/guessed IDs return no private data.
8. Lock contention/deadlock failure produces rollback and safe errors; no automatic retry or ambiguous-success claim.

These are pending SQL/authenticated integration evidence, not passing offline test claims. A real approved/enabled Admin and applied migration are needed. Operator bootstrap/demo initializer execution remains separate work and is not silently performed by this feature.

## Remaining scope and next feature

### Approval tracking correction — 6 October 2026

Live LocalDB reproduction identified a duplicate `ApplicationUser` tracking exception in `UserManager.UpdateSecurityStampAsync`: Identity's username/email validation could load a second instance after the service detached the previously tracked account. The service now explicitly attaches the freshly revalidated target before changing its state and calling Identity. Authorization, reviewed concurrency stamp, Serializable transaction, framework validation and security-stamp invalidation remain unchanged; no migration is needed.

The opt-in `RealIdentityApprovalReachesCommitAndRollsBackStateStampAndHistoryOnFailure` integration test uses real Identity/SQL and existing Approved Admin/Pending Landlord accounts. Set `BASHAHISHAB_ACCOUNT_APPROVAL_VERIFICATION_CONNECTION` only for a designated development database with those accounts. It injects a failure before transaction commit and verifies unchanged approval, enabled state, security/concurrency stamps and lifecycle-history count after rollback. It creates no accounts and commits no approval/history writes. The test reproduced the exception before the fix and passed afterward. Actual successful browser approval still requires operator acceptance.

Post-fix checks: locked restore, structure/configuration, Release build (zero warnings/errors), formatting and JavaScript syntax passed. All 264 unit and 135 integration tests passed with no skips, including both existing live-SQL tests and the approval rollback regression. The end-to-end project still has no tests. The running development app was stopped to release its locked DLL; restart it before browser acceptance.

The genuine business gates remain BR01 landlord-created credentials; BR02 tenant lookup privacy/association eligibility; BR03 Pending/Closed tenancy operations; BR04 unavailable-listing inquiry eligibility; BR05 access after role changes; BR06 payout warnings. No affected workflow was implemented or resolved.

The subsequent [owner property/unit increment](owner-properties-units.md) now prepares that creation/listing feature. Next implement confirmed rental-listing Draft creation/management, then publication/discovery. Verify the prepared Identity/Admin/property transactions on real SQL before production acceptance.
