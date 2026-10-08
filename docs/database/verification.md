# Database migration verification

## Rental module verification — 6 October 2026

No schema or migrations changed. Existing live catalog/migration, foreign-key, CHECK, uniqueness and computed-receipt tests pass against `BashaHishab_Development`. The eleven new real-SQL module tests also pass using real production services and Identity cookies. Covered: concurrent confirmation without over-allocation; persistent replay/payload conflicts; immutable receipt labels; receipt-failure rollback; Active/Pending/Closed rules; Closed refund warnings; narrow Admin payment review; inquiry continuity; maintenance history; both-party due-date acceptance; scoped MVC pages/forms; role blockers/history; passwordless onboarding, masked lookup and single-use Identity setup tokens without provider delivery.

Final checks: structure/configuration, formatting and JavaScript syntax pass; Release build has zero warnings/errors; 286 unit tests and 189 integration tests pass (475 unique passing tests). Two older opt-in tests remain skipped because their separate existing-account/owned-unit verification inputs were not configured. The EndToEnd project still contains no browser automation tests. Real MVC form/cookie tests are integration tests, not a claim of full browser end-to-end coverage.

An expanded Admin-review test revealed that its cleanup originally selected history by actor only. Cleanup now also follows fixture payment/allocation references and runs atomically. The identified three fixture accounts and test property were recovered with checked, parameterized, transaction-scoped cleanup; no existing Admin/user records or schema were changed. The successful rerun includes fixture cleanup. Initial Admin bootstrap and demo-account initialization were not run.

LocalDB pipe names are transient and can change after restart. The test invocation refreshed the running instance pipe immediately before verification; it did not replace the application's existing alias-based connection or modify user secrets. Production services use Microsoft.Data.SqlClient with the configured connection. See [module setup and boundaries](../rental-modules.md).

## Latest live LocalDB verification — 5 October 2026

The user explicitly authorized database application and verification only. SQL Server Express LocalDB 2025 (17.0.1000.7), instance `(localdb)\MSSQLLocalDB`, is now installed and running. `BashaHishab_Development` did not exist before this run. The existing `20261004172636_InitialSchema` migration was found, the model/snapshot comparison reported no pending changes, and that migration applied successfully to the new real development database. No schema, migration, application feature or Admin account was created or changed by this increment other than applying the approved existing migration.

The development connection is `Server=(localdb)\MSSQLLocalDB;Database=BashaHishab_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True`. It uses the operator's Windows identity, contains no SQL password, and is saved in the existing Web project's development user-secret store as `ConnectionStrings:DefaultConnection`. EF tooling separately received `ConnectionStrings__DefaultConnection`; live tests received `BASHAHISHAB_SQL_VERIFICATION_CONNECTION`. The certificate-trust setting is local development only; production configuration is unchanged. No credentials were added to source or environment templates.

| Verification | Actual result |
| --- | --- |
| Existing migration | `20261004172636_InitialSchema`; no new migration generated |
| Database creation/application | Succeeded; EF migration history contains exactly the applied migration |
| Live application table set | 31 tables: 27 business tables and 4 configured role-free Identity tables; EF history is an additional infrastructure table |
| Identity | AspNetUsers, AspNetUserClaims, AspNetUserLogins, AspNetUserTokens; no role tables or account seeds |
| Foreign keys | 69, enabled and trusted; table-level counts agree with EF model |
| Indexes/keys | 112 including primary-key indexes; expected names match model on every table |
| Uniqueness | 46 unique indexes including primary keys (45 on application tables); live duplicate rejection probes passed |
| CHECK constraints | 76, enabled and trusted; table-level counts agree with model; invalid-write probes passed |
| Column mapping comparison | All 273 application columns compared with the existing approved SQL artifact for type, nullability, identity/computed designation, declared text/binary lengths, decimal precision/scale and explicit time precision |
| Relationship/index mapping comparison | All 69 FK names/target tables/NO ACTION delete rules match the existing SQL artifact; 72 CREATE INDEX mappings compared for uniqueness/enabled state; catalog tests match all key/index names, including alternate keys |
| Existing live-SQL tests | 2 passed, 0 failed, 0 skipped |
| Full existing checks | Structure/configuration, Release build (zero warnings/errors), formatting, JavaScript syntax, 264 unit tests and 130 integration tests passed; no skipped tests; EndToEnd project still contains no tests |
| Test transaction/rollback | Multiple real writes and expected constraint failures completed inside the existing test transaction; rollback completed; subsequent direct counts confirmed zero rows in every application table |
| Bootstrap | Not run; AspNetUsers and bootstrap/account history contain zero rows |
| Schema/migration changes | None |

Catalog evidence (tables, columns/types, FK targets/delete actions, index/filter metadata, checks, migration history and row counts) is stored locally in ignored `.tools/sqlserver/live-database-verification.json`. Existing offline schema tests and model/snapshot comparisons provide the documented-model reconciliation; the live tests check table presence/column counts, FK/CHECK counts and trust, expected index/key names, and selected constraint behavior. A separate read-only comparison against the existing approved SQL artifact verifies the column facets and relationship/index properties listed above. Filtered Active/Published uniqueness and nullable-email/opening-event filters are present; Identity token and agreement-acceptance composite primary keys are nonclustered as documented. These checks do not claim exhaustive application authorization, every default/collation/expression equivalence, aggregate financial concurrency, migration Down execution or browser acceptance. Migration rollback was not performed; the verified rollback is the existing probe-data transaction. After the full regression run, direct counts again confirmed all 31 application tables remained empty.

Two direct diagnostic commands initially failed due to loading the SQL client reference DLL instead of its Windows runtime/native dependencies; another diagnostic SELECT needed its RowCount alias quoted. These diagnostic issues were corrected without application/schema changes. Migration application and both live tests had no failures; no remaining schema mismatch was detected.

The database schema is ready for the explicit operator Admin bootstrap. Do not treat this verification as completed bootstrap/login/concurrency acceptance. Next supply the real operator and initial Admin identity fields, choose a password privately, select the Development environment so the saved connection is loaded, and run the command documented in [admin-bootstrap.md](../admin-bootstrap.md). That command has deliberately not been executed here.

## Historical offline verification record

Date: 4 October 2026. Scope: initial EF Core persistence model and migration; no authentication or business workflow implementation.

The user's explicit migration instruction supersedes the earlier no-migration generation gate. It does not resolve the six business decisions in schema section 25 or authorize database application.

## Current artifacts

- 27 business entities and role-free ApplicationUser/Identity support mappings; 31 application tables in dbo.
- InitialSchema migration, designer and model snapshot.
- Idempotent forward SQL: initial-schema.sql; rollback SQL: rollback-initial-schema.sql.
- Seven schema inspection tests added; earlier empty-model/empty-migration test updated.
- No seeded accounts, hashes, phones, credentials or speculative deferred entities.

## Verification scope

The automated tests inspect the exact table set, string user references, restrictive FKs, nonclustered Identity token key, filtered Active/Published uniqueness, inquiry multiplicity, payment target/review structure, full-allocation uniqueness, receipt snapshots/numbering, image metadata/limits, financial-history typed references and actor/operation/UUID uniqueness. They compare the snapshot with the current model and generate forward/rollback SQL offline.

These checks do not execute SQL Server constraints, validate real transactional concurrency, enforce financial immutability, or establish service permissions. SQL Server application/rollback and concurrent financial tests remain unperformed. No database update command was issued. The EndToEnd project has no tests and is not counted as coverage.

## Current command results

| Check | Result |
| --- | --- |
| Locked restore | Passed; packages current and lockfiles unchanged. |
| Project boundaries, module folders, XML/JSON | Passed through scripts/check.ps1. |
| Release build | All seven projects passed; zero warnings/errors. |
| Formatting/analyzers | Passed dotnet format --verify-no-changes and build analyzers. |
| Tests | Two unit + nineteen integration cases passed (21 total). Empty EndToEnd project not counted. |
| JavaScript syntax | Passed. |
| EF migration listing --no-connect | InitialSchema listed; applied status intentionally unavailable without database access. |
| EF has-pending-model-changes | Passed; current model matches the migration snapshot. |
| SQL exports | Idempotent 0→InitialSchema and InitialSchema→0 rollback generated offline. |
| SQL Server application/rollback/concurrency | Not run; no database connection or update attempted. |

## Attempted local database verification

No SQL Server service/instance, LocalDB utility or connection configuration was available. The official SQL Server Express installer was downloaded to ignored .tools/sqlserver and validated against the package checksum and Microsoft signature. Windows canceled the launch requiring administrator consent. No server was installed, no database was created and no migration was applied.

Two opt-in real SQL Server tests and scripts/verify-sqlserver.ps1 are prepared. Live tests remain skipped until a development connection is configured. See [local SQL instructions](local-sqlserver.md). Runtime setup/operator consent or an existing development connection is the remaining blocker.

After adding the live verification harness, the full checks passed: Release build without warnings/errors, formatting/analyzers, project/configuration/JavaScript checks, and 21 existing tests. The two additional real SQL Server tests were explicitly skipped. The new PowerShell script parses and refuses to run without an explicit verification connection. No live database validation is claimed.

Formatter/test/restore hosts required execution outside the filesystem sandbox because their MSBuild/test process communication uses named pipes. No checks were disabled to bypass those restrictions. One nullable test-code build error and one composite-index inspection assertion were corrected before the final passing run.

Technical key-width verification changed agreement_acceptances to a nonclustered composite primary key: BIGINT plus NVARCHAR(450) has a declared 908-byte width, exceeding SQL Server's clustered-key limit. The Identity token composite key is likewise nonclustered. Business identity/cardinality is unchanged.

## Unresolved business workflows

Landlord-created Tenant initial credentials; global tenant-search privacy/eligibility; Pending/Closed tenancy writes; Open-inquiry posting across non-Hidden listing restrictions; historical access after role change; and payout-warning scope/visibility remain gated. No speculative onboarding, warning, notification or correction tables were added.

Use the inspection/export commands in [setup.md](../setup.md). Rollback SQL drops the initial schema/data and is a review artifact, not an automatic cleanup action.

## Subsequent Admin account code

The [Admin account workflows](../admin-accounts.md) reuse AspNetUsers and account_lifecycle_history. No entity mapping or migration was changed. Model/snapshot consistency remains covered by offline checks. Live account/event transaction rollback, concurrency, projections and security-stamp/cookie rejection are pending; no database was provisioned or contacted for this increment.

The subsequent [owner property/unit feature](../owner-properties-units.md) reuses properties/units and the Active-tenancy occupancy projection. No schema/migration was changed. Live owner isolation, PK/FK/rowversion values, uniqueness/transactions, query plans and authenticated browser acceptance remain pending; offline validation tests do not prove those properties.
# Draft listing persistence adapter

The [Draft management increment](../owner-draft-listings.md) reuses rental_listings, listing_audiences, listing_activity and existing Property/Unit/Identity references without a schema/migration change. Offline owner-query SQL translation passed; it did not execute a connection. Creation/content/audience/history transactions, RowVersion concurrency, occupancy races and stored owner isolation remain pending real SQL verification. No database environment was changed.

## Publication persistence adapter

[Owner publication](../owner-listing-publication.md) reuses the same schema and the filtered unique Published-listing index. Offline translation checks passed for parameterized UPDLOCK/HOLDLOCK Unit → Listing queries; no connection was executed. Actual same-Draft and competing-Draft races, occupancy/account-change races, atomic publication history and rollback remain pending real SQL verification. No migration or environment change was made.

## Public query adapter

[Public listing browse/details](../public-listings.md) reuses existing listing/unit/property/audience/tenancy/Identity mappings with no schema change. Offline combined-filter/paging and eligibility-guarded detail/audience projections translate to SQL; only the approved owner display name is projected from Identity. No connection was executed. Actual search collation/values, direct-URL visibility, joins/paging/query plans and rendered privacy remain pending real SQL/browser verification. No migrations/environment changes were made.

## Listing-image adapter

[Listing-image management/rendering](../listing-images.md) reuses listing_images and existing ownership mappings unchanged. Offline parameterized owned-listing lock and public image projections translate to SQL. Real decoder/filesystem tests exercise only isolated temporary files, not invented database behavior. Live database verification is pending for count/position races, metadata defaults, delete/reinsert reorder under immediate uniqueness, IDENTITY_INSERT runtime permissions, authorization/account races and file-journal recovery using committed SQL references. No migration/environment change or SQL connection was made.

## Owner listing lifecycle adapter

[Pause/close](../owner-listing-lifecycle.md) reuses rental_listings/listing_activity and existing ownership/RowVersion mappings without schema changes. Offline queries translate the owner projections and Unit → Listing locks; pure tests check transitions/events. Actual status/event atomic commits, account/owner isolation, concurrent same-token commands and rollback remain pending real SQL. The existing public browse/detail predicate excludes Paused/Closed; database-backed HTTP visibility still needs acceptance verification. No migration, SQL connection or environment change was made.

## Admin listing moderation adapter

[Admin metadata review/Hide/Restore](../admin-listing-moderation.md) reuses rental_listings/moderation_history and existing owner/image/audience mappings unchanged. Offline real SQL projections/locks translate, including target-specific history and only the current owner's Hide reason. Existing schema constraints support both reasoned events; no duplicate unsupported listing_activity event is added. State/event commits, restore provenance against stored history, account/owner privacy, concurrent owner/Admin writers and public visibility remain pending live SQL/browser evidence. No migration/connection/environment change was made.

## Read-only Admin counts adapter

[System overview](../admin-system-overview.md) reuses existing accounts/properties/units/listings/images without model or migration changes. Offline account/listing conditional COUNT_BIG SQL translates without private field projections; actual empty/mixed-state totals, execution plans, authenticated permissions and rendered count privacy remain pending real SQL/browser verification. Queries do not introduce stored statistics, writes or fake persistence. No SQL/environment change or connection was made.
