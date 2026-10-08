# Local setup

## Rental module setup

Use the existing Development connection/user secrets and migrated LocalDB. No new migration is required for the [rental modules](rental-modules.md). Start the application normally and use approved/enabled role accounts. Tenant invitation delivery is intentionally pending until an approved provider implements `ITenantInvitationDelivery`; `TenantInvitations:PublicOrigin` alone does not send mail. Optional explicit acceptance-account setup is documented in [the fixture instructions](rental-modules.md#acceptance-account-setup), with configuration-supplied phones and secret credentials. It is Development-only, never runs at startup and does not bootstrap an Admin.

## Toolchain

- .NET SDK 10.0.401; target net10.0. Pin in global.json, latest patch roll-forward within the feature band.
- ASP.NET Core/EF Core/Identity package baseline 10.0.12.
- SQL Server is the approved future persistence target, not required for the foundation shell.
- PowerShell 7 for scripts; Node.js optional for the JavaScript syntax check. No TypeScript or separate frontend build exists.

.NET 10 is the selected LTS baseline: [Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy), [SDK downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Package versions are centralized in Directory.Packages.props. Each project has a generated packages.lock.json; locked restore rejects unreviewed graph changes.

This workspace has an ignored portable SDK in .tools/dotnet, downloaded from Microsoft's release metadata and verified with SHA-512. It is not committed or a machine-wide installation. Fresh checkouts require the pinned SDK installed normally or supplied at that path. scripts/dotnet.ps1 prefers the local SDK, otherwise resolves dotnet on PATH; caches stay under .tools.

## Commands

```powershell
./scripts/dotnet.ps1 restore BashaHishab.sln --locked-mode
./scripts/dotnet.ps1 tool restore
./scripts/check.ps1 -SkipRestore
./scripts/dotnet.ps1 dev-certs https --trust
./scripts/dotnet.ps1 run --project src/BashaHishab.Web --launch-profile https
```

Certificate trust is an explicit developer setup step, not automated by the project. Launch URL: https://localhost:7143; HTTP 5143 redirects to HTTPS. The SDK's first use may create a development certificate. Do not commit private certificates.

## Configuration

Local database setup was completed on 5 October 2026: `BashaHishab_Development` on `(localdb)\MSSQLLocalDB`, existing InitialSchema applied and both live catalog/constraint tests passed. The connection is stored in the Web project's existing development user secrets, using Windows authentication; production settings are unchanged. `ASPNETCORE_ENVIRONMENT=Development` loads this local secret for normal runtime/operator commands. EF design-time tooling still requires the environment variable below. No Admin bootstrap was run; see [current database verification](database/verification.md).

ASP.NET Core loads appsettings.json, environment-specific appsettings, development user secrets, environment variables and command-line configuration. This project adds no dotenv loader. .env.example and infrastructure/environments/*.env.example show names to configure through shell/secret manager/hosting.

Set your approved SQL Server connection through native configuration before resolving persistence or using EF tooling:

```powershell
$env:ConnectionStrings__DefaultConnection = 'YOUR_LOCAL_SQL_SERVER_CONNECTION'
```

SQL Server registration validates a supplied connection string at startup. A blank value allows the foundation shell to run, but resolving DbContext fails with a configuration error. The design-time factory reads environment variables only, independently of working directory; set ConnectionStrings__DefaultConnection for EF commands. Neither configuration nor context creation connects to SQL Server. Media__StoragePath now configures local listing-image storage: use an absolute persistent directory outside wwwroot with application read/write/delete access. No directory/value is provisioned automatically. Image metadata operations require real SQL; the complete file/journal and SQL permission setup is documented in [listing images](listing-images.md). Hosted key persistence remains separate setup work. Production must set AllowedHosts to its real hostname; committed config only permits localhost/127.0.0.1. Never store live credentials in templates/appsettings/source.

The local dotnet-ef tool is pinned to 10.0.12. After configuring the environment and building Release, inspect the context without database access:

```powershell
./scripts/dotnet.ps1 ef dbcontext info --project src/BashaHishab.Infrastructure --startup-project src/BashaHishab.Web --configuration Release --no-build
```

The initial persistence model and InitialSchema migration are generated. Identity authentication services and the confirmed account MVC routes are now registered; see [authentication scope](authentication.md). No automatic migration/database creation or user bootstrap runs at startup.

Initial Admin setup is available only through the explicit [operator bootstrap command](admin-bootstrap.md). Configure required identity/operator fields and the existing SQL connection, then run `./scripts/dotnet.ps1 run --project src/BashaHishab.Web --configuration Release --no-launch-profile '--' bootstrap-admin`. Password entry is hidden; any existing Admin blocks setup. No account has been created here; live SQL execution remains pending.

Anonymous GET forms at /account/login and /account/register/tenant or /account/register/landlord work without SQL. Real login, registration, password changes and authenticated cookie revalidation require the configured database with the migration applied. Use local HTTPS: Secure cookies are never downgraded for development. No fake account/data store is available. Email/SMS recovery delivery and hosted persistent Data Protection key configuration remain separate setup work.

## Migration inspection

With the configured environment variable, inspect or export migrations without connecting to a database:

```powershell
./scripts/dotnet.ps1 ef migrations list --no-connect --project src/BashaHishab.Infrastructure --startup-project src/BashaHishab.Web --configuration Release --no-build
./scripts/dotnet.ps1 ef migrations has-pending-model-changes --project src/BashaHishab.Infrastructure --startup-project src/BashaHishab.Web --configuration Release --no-build
./scripts/dotnet.ps1 ef migrations script 0 InitialSchema --idempotent --project src/BashaHishab.Infrastructure --startup-project src/BashaHishab.Web --configuration Release --no-build --output docs/database/initial-schema.sql
./scripts/dotnet.ps1 ef migrations script InitialSchema 0 --project src/BashaHishab.Infrastructure --startup-project src/BashaHishab.Web --configuration Release --no-build --output docs/database/rollback-initial-schema.sql
```

The rollback script drops the initial tables and their data; it is provided for review and disposable acceptance databases, not automatic production execution. SQL scripts contain no configured connection string or credentials. Applying the migration and testing real SQL Server constraints/concurrency remain separate work. Six unresolved business workflows remain gated in schema section 25; the migration grants no permissions or financial command behavior.

## Frontend assets

Bootstrap CSS and bundle are checked in under wwwroot/lib/bootstrap and served locally. To restore the exact pinned files, run ./scripts/restore-frontend.ps1; it verifies the package SHA-512 integrity before copying only the three approved assets/license. No npm application or separate frontend build is required. The browser transport module is configured but no business HTTP call is wired yet.

## Public website contacts and SEO

Configure PublicWebsite:SupportEmail, PublicWebsite:PrivacyEmail and PublicWebsite:BaseUrl only when approved values are available. OperatorName defaults to BashaHishab. The public contact page and canonical/sitemap output do not invent missing values. See [public website](public-website.md).
