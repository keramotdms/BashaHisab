# Identity and authenticated actors

## Subsequent confirmed integration

[Rental modules and decision amendment](rental-modules.md) adds passwordless Landlord-created Tenant accounts, masked lookup, the guarded email invitation abstraction/recipient setup and Admin-only Landlord↔Tenant changes. Current-role resource checks, account approval/enabled status, security-stamp revalidation and transactional dependency blockers remain authoritative. No Landlord password setting or retrieval is permitted. Without the approved delivery provider, invitations stay pending and tokens are not generated or exposed. Role changes approve the new role atomically and invalidate existing authorization sessions; former-role access does not continue.

Implemented on 5 October 2026 from PRD F01, the approved authentication amendments and schema section 3. Existing architecture, ApplicationUser mappings and migration remain unchanged. No SQL Server was installed, provisioned or contacted; no authentication store or fake persistence was added.

## Implemented

- ASP.NET Core IdentityCore, existing role-free EF user store, SignInManager, default framework password hasher/validators, lockout, security-stamp validator and token providers. Runtime Identity key length 128 and schema version 1 match the existing model/design-time mapping.
- Existing ApplicationUser fields: string Id, FullName, optional Email/NormalizedEmail, required canonical PhoneNumber, opaque generated UserName, PrimaryRole, ApprovalStatus, IsEnabled, CreatedAt and standard Identity security fields. No duplicate profile/user/role/password table or schema change.
- Email login uses UserManager normalization; phone login uses one canonical international number. Input accepts explicit international '+' numbers with common display separators, strips those separators, and rejects local-prefix guessing/non-ASCII digits/overlong input. This checks E.164 representation, not ownership or national numbering-plan validity. New-credential verification is not bypassed by an edit endpoint: no email/phone change endpoint is exposed.
- Optional blank email becomes NULL. A custom user validator enforces optional email format/uniqueness and canonical phone/uniqueness in addition to Identity's standard validator. RequireUniqueEmail is false because Identity's built-in flag would also make email required. Existing SQL unique phone and filtered normalized-email indexes remain the final concurrent-write protection.
- Tenant/Landlord self-registration paths assign only their server-selected role, Enabled and PendingApproval. Identity creates the password hash. Account, Registered event and RoleAssigned event commit in one actual EF transaction; only after commit is a session issued. There is no automatic approval, Admin self-registration, landlord-created initial credential flow or seed execution. The separate [operator bootstrap](admin-bootstrap.md) creates the initial Approved/Enabled Admin only when explicitly invoked; no account is created during startup. Transient failures are not blindly retried; ambiguous commit/sign-in failures need live integration verification.
- Password login uses PasswordSignInAsync with lockoutOnFailure=true and generic failure messages. Opaque usernames cannot be used as login identifiers. Disabled or invalid-role/state users cannot sign in; PendingApproval is allowed to authenticate.
- Cookie logout uses Identity SignOutAsync. Ordinary password change requires the current password and uses ChangePasswordAsync; Identity updates the security stamp and RefreshSignInAsync preserves the current session. No custom hashing, plaintext storage or password/token history.
- Authentication middleware precedes authorization. Secure/HttpOnly/SameSite=Lax cookies, HTTPS, antiforgery on all state-changing MVC forms, no-store account responses and local-only post-login redirects are configured.
- SecurityStampValidator checks every cookie request. AccountCookieEvents also checks current enabled/role/approval state and rejects stale/disabled/invalid cookies. Database-backed revalidation fails closed if persistence is unavailable. Do not disable validation to make authenticated requests work offline.
- PrimaryRole is the only role source. The claims factory removes any framework stored role claims before mapping the approved primary role; extra AspNetUserClaims cannot add another role. No role manager or role tables are introduced.

## Authorization and backend integration

Application defines IAuthenticatedUserContext, authentication contracts, AccountIdentityRules and AccountPermissions without ASP.NET/EF dependencies. Infrastructure resolves the current Identity user/security stamp and maps current stored role, approval and enabled state to the existing BusinessActor. Anonymous context returns null without resolving persistence. Authenticated context never derives authority from client DTOs or an approval/role claim alone.

Web registers explicit policy handlers. Default `[Authorize]` requires approved/enabled business access. Account.SignedIn separately permits enabled Pending users to see account status or change their password. Landlord/Tenant policies restrict role entry; Admin.AccountAdministration, Admin.ListingModeration and Admin.SystemCounts cover the explicitly approved areas. Payment.Review admits Landlord/Admin role entry only: the existing payment validator must still restrict Admin to review of a Landlord-submitted claim and prohibit self-review. A policy passing never implies resource ownership, permission to every operation in that area or bypass of business validation.

For a future protected business action, resolve the actor through IAuthenticatedUserContext, obtain the resource context from authoritative persistence, and pass both to the existing validation service. For example, PropertyUnitValidationService.ValidateProperty(request, actor) applies the same approval/role rules to this actor; ValidateUnit also checks property ownership. Never bind a BusinessActor, owner, balances or account states from a form. Stateful checks must be repeated in the future database transaction. No business write endpoint or simulated execution was added here.

The subsequent [Admin account feature](admin-accounts.md) now implements approval and enable/disable execution with atomic state/history/security-stamp updates. Role-change execution remains unimplemented. The cookie/context checks consume current persisted states. No old-record permissions are inferred after a role change (BR05).

## MVC contract

The consumer is the same MVC browser frontend. No JSON API/separate application is introduced.

| Method / route | Contract and authorization |
| --- | --- |
| GET /account/login | Anonymous sign-in form; optional ReturnUrl. Works without SQL. |
| POST /account/login | Identifier (email/international phone), Password, optional ReturnUrl; antiforgery; failure returns form, success local redirect/status. Identity store/SQL required. |
| GET /account/register/tenant or /landlord | Anonymous registration form. Other roles return 404. Works without SQL. |
| POST same registration paths | FullName, PhoneNumber, optional Email, Password, ConfirmPassword; antiforgery; only path-selected role; success redirects to status after pending-account login. SQL required. |
| POST /account/logout | Antiforgery; Identity session sign-out, redirect home. GET cannot log out. |
| GET /account/status | Account.SignedIn policy; current role/approval status, not a business dashboard. |
| GET/POST /account/change-password | Account.SignedIn; POST CurrentPassword, NewPassword, ConfirmPassword and antiforgery. SQL required. |
| GET /account/access-denied | Anonymous safe explanation, HTTP 403. |

Validation failures return MVC forms with escaped messages. Missing/failed storage uses the existing sanitized error handler, never a fake successful account/operation. Anonymous forms/root still run with no connection configured; resolving persistence-dependent POST actions or authenticating a cookie requires a configured and working database.

## Security configuration and remaining delivery work

Framework password complexity, lockout count/duration, cookie lifetime/sliding behavior and token expiration defaults are retained, not represented as newly approved business policies. Current defaults come from the installed Identity/Cookie options; there is no Remember Me feature and sign-in is nonpersistent. Explicit security-policy overrides and production persistent Data Protection keys belong to deployment configuration and must be reviewed before hosting. Revalidation on every request is a conservative technical choice and adds database reads.

Framework configuration references: [Microsoft Identity configuration](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0) and [role-free Identity model customization](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0).

Default framework reset/email/phone token providers are available. Email/SMS OTP recovery delivery, provider credentials, channel-specific verification/rate limits and end-to-end recovery remain incomplete. No reset tokens are returned in HTTP responses/logs, no outbound messages are sent, and no reset/credential-change route pretends verification occurred. This delivery configuration is separate from P0 business notifications and from BR01.

## Verification boundaries and next work

Unit tests cover identifier representation, optional email/input limits, exact primary-role mapping, invalid-state denial, Pending vs Approved/disabled permission checks, Admin restrictions and compatibility with existing service validation. Database-free integration tests cover framework password hashing, store/security configuration, sign-in state gate, trusted role-claim mapping, MVC forms, challenges, no Admin signup, POST-only logout and antiforgery. They use real framework components and no in-memory database/user store. The dummy connection in the DI-resolution test is never opened.

Final checks on 5 October 2026: locked restore, structure/configuration, Release build (zero warnings/errors), formatting and JavaScript syntax passed. 72 unit and 33 integration tests passed (105 total); two live-SQL tests skipped. The end-to-end project remains empty. The real Identity sign-out component also expired the Secure/HttpOnly application cookie without querying SQL in the component test.

Live SQL still blocks real registration/uniqueness races/history rollback, password login/lockout/reset/change, issued-cookie security-stamp/disabled-account behavior, migration/catalog verification and fixture/bootstrap acceptance. Database-backed financial execution remains unverified. No end-to-end browser acceptance is claimed.

Six genuine business decisions remain unchanged: BR01 landlord-created initial credentials; BR02 tenant lookup privacy/association eligibility; BR03 Pending/Closed operations; BR04 unavailable-listing Open inquiry posting; BR05 prior-record access after role changes; BR06 payout warnings. No affected workflow was implemented.

The subsequent [Admin increment](admin-accounts.md) implements the approval/enable/disable commands, and [owner property/unit management](owner-properties-units.md) adds scoped creation and private lists. Next implement owner rental-listing Draft creation for owned units. Database-backed authentication/Admin/property behavior must be verified against real SQL before acceptance. Resolve BR01–BR06 before implementing their affected workflows.
