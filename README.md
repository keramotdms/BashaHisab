# BashaHishab

## Interactive frontend prototype

The normalized frontend visual preview is available locally at `/design`. It uses fictional records and browser-only demo state, not live application data. See [preview coverage and instructions](docs/frontend-visual-preview.md).

The `gh-pages` branch contains the standalone prototype, including `BashaHishab-design-preview.zip`. Download and extract that ZIP on another computer, then open `index.html`; no .NET or SQL Server is needed. Repository access is required while the repository is private. A hosted Pages URL is usable only after GitHub Pages is enabled and deployed successfully.

The confirmed rental role modules are now implemented: tenant association/setup boundary, tenancies, bills, payments/receipts, prepaid/deposit ledgers, maintenance, inquiries, agreements, collections, payout warnings and dependency-checked Admin role changes. See [module permissions, routes and verification](docs/rental-modules.md). Existing architecture and InitialSchema are unchanged. Actual invitation delivery needs an approved email provider; new account-deletion scope remains gated.

After login, `/dashboard` opens the daily workspace; account settings remain at `/account/status`. Visitors can use the header Login/Create account controls, and signed-in users can access settings and sign out through the account menu. [Self-service account deletion scope](docs/account-deletion-scope.md) records the newly confirmed Admin-review and dependency-blocking requirements; request submission is not yet implemented.

[Frontend design](docs/frontend-design.md) uses reusable, static Blazor components within MVC for public pages, account screens and landlord/Admin workspaces. Existing routes, forms, authorization and backend services remain in place.

Approved architecture: ASP.NET Core MVC/Razor, Application, Domain, Infrastructure and SQL Server/EF Core. Identity, Admin account workflows, owner property/unit records, Draft management/publication, public listing browse/search/details and owner listing images are prepared. The existing schema is now applied and verified on real LocalDB; live application workflow/concurrency and browser acceptance remain pending.

On 5 October 2026, `20261004172636_InitialSchema` applied successfully to the new `BashaHishab_Development` database on `(localdb)\MSSQLLocalDB`. The local connection is saved in development user secrets; both existing live-SQL tests passed and probe rollback left all application tables empty. No Admin/bootstrap or demo initialization was run. See [database verification](docs/database/verification.md) for evidence, limits and the next operator step.

Database-independent backend validation covers the confirmed property/unit, listing/media metadata, billing, payment, ledger, maintenance and tenancy lifecycle rules. See [service contracts, trust boundaries and gates](docs/backend-services.md). [Identity and authenticated actors](docs/authentication.md) now provide MVC account forms, real Identity/EF authentication adapters, current account-state checks and explicit authorization policies. Authenticated execution requires SQL; no fake persistence or unrelated business HTTP endpoints are provided.

[Admin accounts](docs/admin-accounts.md) adds protected account listing, approval, enable/disable and lifecycle history screens/services. Real transactions and session invalidation are prepared; live SQL verification is pending. The schema/migration is unchanged.

[Owner properties and units](docs/owner-properties-units.md) adds owner-scoped creation/listing services, forms, pagination and read-only derived occupancy. The existing schema/migration is unchanged; real SQL verification is pending. Rental advertisement/public-discovery workflows remain separate work.

[Owner rental-listing Drafts](docs/owner-draft-listings.md) adds private Draft creation for owned vacant units, content/audience updates, stale-edit protection, lists/details and creation history. The existing schema/migration is unchanged. The publication command is now implemented separately below; public discovery and media operations remain separate work, and live SQL verification is pending.

[Owner listing publication](docs/owner-listing-publication.md) now adds Draft → Published with owner/role/version/content/vacancy/uniqueness validation, Unit → Listing locking and atomic lifecycle history. No schema/migration changed; live concurrency verification is pending. Public search/discovery is implemented separately below; media operations remain separate work.

[Public listings](docs/public-listings.md) now provides anonymous browse/search and eligible details with approved filters, pagination and minimal public projections. Future/unavailable/non-Published/occupied listings are excluded, including direct detail URLs. The schema/migration is unchanged; real SQL/browser verification remains pending. No inquiries/contact/applications/booking are implemented.

[Listing images](docs/listing-images.md) adds owner upload/replacement/removal/reordering and public card/detail rendering with missing-image fallbacks. Actual JPEG/PNG decoding enforces the confirmed 4,194,304-byte maximum and four-image limit. Local storage requires an absolute Media__StoragePath outside wwwroot; SQL-backed ownership/serialization and filesystem recovery are prepared without fake persistence. No schema/migration changed; live SQL/media acceptance remains pending.

[Owner listing lifecycle](docs/owner-listing-lifecycle.md) adds Published → Paused and Published/Paused → Closed with protected owner screens, review-token validation, Unit → Listing serialization and atomic listing activity. Existing public predicates exclude Paused/Closed from browse and direct details. No reactivation, Admin control or schema change was added; real SQL/browser verification remains pending.

[Admin listing review/moderation](docs/admin-listing-moderation.md) adds protected metadata review, reasoned Published/Paused → Hidden and Hidden → Paused commands, stale-version checks, atomic moderation history and the owner's approved Hide reason. Public browse/direct details exclude Hidden and restored Paused listings. No schema/account-management change or private-inquiry access was added; live SQL/browser verification remains pending.

[Admin system overview](docs/admin-system-overview.md) adds read-only /admin/overview with account role/approval/enabled counts, property/unit/image totals and listing totals for existing lifecycle states. It uses real server-side aggregates and the existing Admin.SystemCounts policy. No individual private data, mutation, chart, financial summary or schema change was added; actual SQL counts/browser verification remains pending.

## Start here

- [Architecture and unresolved decisions](docs/architecture.md)
- [Local setup and configuration](docs/setup.md)
- [Foundation scope](docs/foundation.md)
- [Final project tree](docs/project-tree.md)
- [Checks and test status](docs/testing.md)
- [HTTP contract boundaries](docs/api/README.md)
- [Database review gate](docs/database/README.md)
- [Hosted deployment checklist](infrastructure/hosting/README.md)

Install the SDK pinned in global.json. On this workspace a checksum-verified local SDK is available in ignored .tools/dotnet. PowerShell 7 wrappers use it automatically and keep NuGet/tool caches under .tools.

```powershell
./scripts/dotnet.ps1 restore BashaHishab.sln --locked-mode
./scripts/dotnet.ps1 tool restore
./scripts/check.ps1 -SkipRestore
./scripts/dotnet.ps1 run --project src/BashaHishab.Web --launch-profile https
```

The root renders a neutral project-foundation page with locally served Bootstrap assets. MVC composition, SQL Server registration, the mapped DbContext/design-time factory, shared browser JSON transport, and sanitized HTML/JSON errors are configured. The shell and anonymous account forms require no database connection. The initial EF Core migration models 27 business tables and four role-free Identity tables; forward/rollback SQL is available in docs/database. InitialSchema has been applied to the local BashaHishab_Development database; no hosted database has been configured. Real login, pending self-registration, password changes, Admin account workflows, owner property/unit creation/listing and rental-listing Draft management use existing persistence once SQL is configured; their live behavior remains unverified. Recovery delivery, role-change execution, demo fixture initialization and remaining rental workflows are unimplemented.

Do not commit credentials or runtime media/backups. Environment example files are documentation templates and are not automatically loaded by ASP.NET Core.

The [initial Admin bootstrap](docs/admin-bootstrap.md) is an explicit operator command: `./scripts/dotnet.ps1 run --project src/BashaHishab.Web --configuration Release --no-launch-profile '--' bootstrap-admin`. Configure identity/operator metadata and the SQL connection as documented; enter the password privately. Existing Identity hashing, serializable initial-Admin guard and atomic bootstrap history are used. No automatic seed, MVC bootstrap endpoint or schema change was introduced. Live SQL verification remains pending.

## Public website

The homepage now includes real public rental listings and editorial brand content. About, How it works, role guides, Help, Contact, Rental safety, Privacy, Terms, Cookies and Accessibility are available without login. See [public website setup and verification](docs/public-website.md) for contact/origin settings and content boundaries.
