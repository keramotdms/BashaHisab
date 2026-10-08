# Real SQL Server migration verification

Current status (5 October 2026): SQL Server Express LocalDB 2025 (17.0.1000.7) is installed; MSSQLLocalDB is running. The existing InitialSchema migration applied to the new BashaHishab_Development database. Both existing live-SQL tests passed, and all application tables are empty after probe rollback. Admin bootstrap was not run. See [verification evidence and scope](verification.md).

Install SQL Server Express LocalDB using the [official Microsoft download](https://www.microsoft.com/en-us/download/details.aspx?id=108836), or designate an existing development SQL Server. LocalDB is a real SQL Server engine running in user mode; see [Microsoft LocalDB documentation](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb?view=sql-server-ver17). No in-memory provider is substituted.

The verified bootstrapper is in ignored .tools/sqlserver/SQL2025-SSEI-Expr.exe. The LocalDB MSI at .tools/sqlserver/media/SqlLocalDB.msi was downloaded directly from Microsoft's signed bootstrapper manifest, verified by SHA-256 and Microsoft Authenticode, and installed successfully with exit code 0. No further installation is needed for this machine.

The approved local connection is saved in the existing Web project's development user secrets as ConnectionStrings:DefaultConnection. Run the application/bootstrap with ASPNETCORE_ENVIRONMENT=Development to load it. The design-time factory intentionally reads environment variables only, so continue supplying the connection variable for EF commands and the verification variable below for live tests. No production configuration was changed.

After LocalDB installation, configure a dedicated local development database:

```powershell
$env:BASHAHISHAB_SQL_VERIFICATION_CONNECTION = 'Server=(localdb)\MSSQLLocalDB;Database=BashaHishab_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
./scripts/verify-sqlserver.ps1 -ApplyMigration
```

This trust setting is for the local development instance. Hosted security stays independently configured. Credentials stay in environment/local secrets. For an existing development instance, set the verification variable to its approved connection through the environment. The account needs migration/schema permissions and verification DML rights. The script temporarily supplies the value to the design-time factory without printing it.

Use `./scripts/verify-sqlserver.ps1` without `-ApplyMigration` to inspect an already migrated database. Missing configuration or a failed command fails the script. It does not silently count skipped tests as real verification.

SqlServerDatabaseTests compares applied migrations and the live table/column/FK/CHECK/index catalog with the model. It probes foreign-key, CHECK and unique constraints for unit attributes, bill references, review state, availability, Active occupancy, billing month, image metadata, reviewer separation and single positive allocation; it checks computed receipt numbering.

Probe fixtures are rolled back; no demo credentials or rows are retained. Tests do not claim service authorization, receipt-existence enforcement, historical immutability or aggregate balance serialization. Probe-data rollback is different from migration Down verification. These two tests are skipped when the verification environment variable is absent; build/offline test results are not live SQL evidence.
