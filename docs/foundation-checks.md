# Foundation check results

Date: 4 October 2026 (Asia/Dhaka). Scope: structural foundation, not product acceptance.

| Check | Result |
| --- | --- |
| Microsoft SDK SHA-512 verification | Passed; portable SDK 10.0.401 / runtime 10.0.12. |
| Solution restore and --locked-mode verification | Passed; seven generated lock files and matching dependency graphs. |
| Project references/module folders/config XML+JSON | Passed. |
| Release build/C# type and Razor compilation | Passed; seven projects, zero warnings/errors. |
| dotnet format --verify-no-changes --no-restore | Passed; no required changes. |
| Unit architecture boundaries | Two tests passed. |
| Foundation integration checks | Twelve tests passed: host shell/routes, local assets, SQL provider/configuration and sanitized errors. |
| EF design-time tooling | Passed; context info reports the SQL Server provider without connecting or creating a schema. |
| Bootstrap restore | Passed; pinned 5.3.8 package integrity verified, three assets/license copied. |
| End-to-end project | Builds; no tests yet, intentionally not counted as coverage. |
| Node.js syntax check | Passed for all custom frontend JavaScript files. |
| PowerShell script syntax | Passed for all four scripts. |

Run: ./scripts/check.ps1 -SkipRestore after restore; default also validates locked restore. No standalone TypeScript/ESLint/Stylelint stack exists. Build analyzers treat warnings as errors.

The initial restricted build encountered compiler-server/process communication limits. Validation was completed outside the execution sandbox; checks use single-node build with build servers disabled to avoid that dependency. The source solution itself compiles successfully.

No SQL schema/migration/database test, real login/recovery, business workflow, deployment, load or backup recovery success is claimed. See testing.md and architecture B9 for later verification.
