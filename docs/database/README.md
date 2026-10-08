# Database foundation and migration status

The canonical database dictionary is [schema.md](schema.md), reconciled from the [consolidated review](consolidated-review.md). The user subsequently authorized EF Core migration generation. Six unresolved business workflows remain in schema section 25; persistence does not grant their permissions or choose their behavior.

The initial model contains 27 business tables and four Identity support tables using a string-key ApplicationUser and one PrimaryRole column. No Identity role tables, custom credential system, speculative P1 entities, corrections/reversals or deductions were added. Domain data shapes remain in the approved feature folders; EF configuration, Identity-specific types and migrations remain in Infrastructure.

Created artifacts:

- InitialSchema migration and designer in src/BashaHishab.Infrastructure/Persistence/Migrations.
- BashaHishabDbContextModelSnapshot in that directory.
- [Idempotent forward SQL](initial-schema.sql) and [rollback SQL](rollback-initial-schema.sql).
- Offline model/migration/SQL tests in DatabaseSchemaTests.cs.

Current results and limitations are in [verification.md](verification.md); inspection/export commands are in [setup.md](../setup.md). No connection to SQL Server, migration application, executable seeds or automatic startup EnsureCreated/Migrate occurred. Rollback drops the initial tables/data and must not be run casually against production.

The migration supplies PK/FK relationships, nullability/types, CHECK constraints, filtered uniqueness, immutable receipt snapshot storage and persistent idempotency structure. It does not supply authorization, cross-table context validation, transaction-based receipt/child existence, history-write enforcement, nonnegative aggregate concurrency protection or idempotent command execution. These need the approved application services and real SQL Server tests before financial operations are enabled.

Next database validation is application/rollback in a disposable SQL Server database and direct constraint tests under a separately authorized database setup. Do not advance into unresolved workflows merely because their records can be stored.

The user authorized local migration application, but runtime discovery found no SQL Server or connection and Windows canceled the administrator-required installer launch. [Local SQL setup and verification](local-sqlserver.md) records the remaining environment step and prepared verifier; no migration has been applied yet.
