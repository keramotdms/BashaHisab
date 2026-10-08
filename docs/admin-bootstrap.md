# Operator-run initial Admin bootstrap

The explicit `bootstrap-admin` process creates the initial account only. It never runs during normal application startup, opens no web endpoint and applies no migrations. The existing schema is unchanged.

## Operator instructions

Use an already migrated SQL Server database. Supply the existing `ConnectionStrings:DefaultConnection` through the approved hosting secret configuration or your current process environment. No database is installed or created by this command.

Configure these values through environment variables or ASP.NET configuration:

| Setting | Required | Validation |
| --- | --- | --- |
| BootstrapAdmin__FullName | Yes | Nonblank, at most 120 characters |
| BootstrapAdmin__PhoneNumber | Yes | Explicit international phone beginning with +; existing canonical normalization and uniqueness |
| BootstrapAdmin__Email | No | Valid email, at most 256 characters; existing case-insensitive uniqueness |
| BootstrapAdmin__OperatorIdentifier | Yes | Nonblank operator attribution, at most 200 characters |

From the repository root, run:

```powershell
./scripts/dotnet.ps1 run --project src/BashaHishab.Web --configuration Release --no-launch-profile '--' bootstrap-admin
```

The quoted '--' preserves the argument separator through the PowerShell wrapper. Enter and repeat the password at the terminal; input is hidden. Escape cancels. Do not put passwords in command arguments, checked-in files or shell history. For unattended operator execution, supply `BootstrapAdmin:Password` using private secret configuration (environment name `BootstrapAdmin__Password`); remove temporary process secrets afterward. Configuration does not automatically load `.env` files. Use the same deployment environment and connection configuration as the intended application database. The command does not need a browser, HTTP port or media directory.

For an already published deployment, run `dotnet BashaHishab.Web.dll bootstrap-admin` from the published application's directory. Use `bootstrap-admin --help` to inspect inputs without connecting to SQL. Exit code 0 means successful setup (or help); 1 means refusal, validation failure or setup failure. Identity validation failures expose error codes, never passwords or submitted identity values. Other failures are sanitized rather than dumping database exceptions/connection strings.

## Identity, guard and atomic history

The account uses existing `ApplicationUser`, string Identity key, generated opaque username and `UserManager.CreateAsync` with the existing password validators/hasher. PrimaryRole is `admin`, ApprovalStatus is `Approved`, IsEnabled and LockoutEnabled are true. Phone/email ownership verification is not fabricated. No cookie/login session is created by bootstrap.

Any existing Admin blocks the bootstrap, including Pending Approval or disabled accounts. This command never updates such an account, resets a password, re-enables an account or creates a second Admin. A serializable transaction and SQL Server `UPDLOCK, HOLDLOCK` on the entire Admin role range serialize competing bootstrap requests, including an empty range. No unique restriction on all Admin accounts or speculative singleton table is added.

Identity creation and the two `BootstrapCreated`/`BootstrapApproved` lifecycle events commit together. Events preserve UTC time, affected account, approved role/status/enabled values, operator identifier and `OperatorBootstrap` source. ActorUserId is null under the existing approved bootstrap exception; no fictional prior administrator is created. Validation/history failure rolls back the transaction. No automatic retry is attempted. If connection loss makes commit outcome uncertain, inspect the database for an existing Admin before retrying; the guard will refuse a committed setup.

## Verification and scope

### Diagnostic-only reporting (6 October 2026)

On failure, the explicit command now writes credential-free diagnostics to standard error alongside the existing failure warning and exit code. A process-local Activity records the current stage and flows through existing asynchronous service calls. Stages distinguish configuration/input/password acquisition and confirmation, service registration, host build, scope creation, service resolution, transaction start, initial Admin guard, Identity user preparation/creation, lifecycle history preparation/persistence, transaction commit and disposal. No diagnostic event is saved in the database and no new logging provider or file sink is enabled.

Exception reporting includes the bounded exception/aggregate-inner chain, type, hexadecimal HResult and throwing type/method where available. SQL errors include number, state, class and line; recognized framework failures have fixed explanatory text. Raw exception messages, full stack traces/file paths, SQL statements/parameters, duplicate values, configuration, Admin input, passwords and credentials are never printed. Unrecognized message text is explicitly withheld rather than assuming it is safe. This diagnostic change does not alter Identity validators, bootstrap guards, transaction/write behavior, return outcomes or retry policy.

To reproduce manually in the same PowerShell session containing your already configured Admin fields:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
./scripts/dotnet.ps1 run --project src/BashaHishab.Web --configuration Release --no-launch-profile '--' bootstrap-admin
```

The command retains its normal bootstrap behavior: a manually authorized successful run will create the Admin. Diagnostics do not automatically invoke it or provide a dry-run creation path. This increment did not run it. Share only the emitted failure stage and sanitized diagnostic lines; do not share your password or secret-store contents.

Offline tests cover first-run/initialized guard rules, bootstrap history, input bounds, real Identity DI/password configuration, generated range-lock SQL, invalid input before persistence, help/argument handling and absence of web endpoints. These tests do not simulate successful persistence. Locked restore, structure/configuration checks, Release build (zero warnings/errors), formatting, 264 unit tests, 128 integration tests and JavaScript syntax passed. Two real-SQL tests were skipped; the end-to-end project contains no tests. The documented PowerShell help invocation also exited successfully without SQL or a web server. Real SQL verification of creation, uniqueness, concurrent bootstrap attempts, rollback, persisted attribution and subsequent login remains pending. Existing SQL tests are opt-in; no SQL environment is provisioned here.

Six business decisions remain outside this increment: landlord-created credentials; tenant lookup/privacy; Pending/Closed tenancy permissions; unavailable-listing inquiry eligibility; access after role changes; payout warnings. Recommended next feature: the separately approved local/test demo fixture initializer with configuration-supplied credentials/phones and attributable approval, followed by real SQL acceptance when a database is available.
