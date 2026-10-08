# Foundation scope

The user approved docs/architecture.md and authorized structural setup only on 4 October 2026. This scope supersedes the earlier architecture-review hold for foundation work, not outstanding product decisions or schema gates.

## Created

Seven-project solution: Web, Application, Domain, Infrastructure, UnitTests, IntegrationTests and EndToEndTests. Dependencies follow the approved architecture; Domain/Application have no web/database packages. Web composes infrastructure through AddFoundation, with MVC/Razor/antiforgery/HTTPS and a neutral shell. Infrastructure registers a scoped empty BashaHishabDbContext using the SQL Server provider. Connection configuration is validated without exposing its contents. A design-time factory and pinned local dotnet-ef tool support the later reviewed migrations.

Eleven feature boundaries appear in Application/Domain and Web Contracts/ViewModels/Views: Accounts, PropertyUnits, Marketplace, Inquiries, Tenancies, Billing, Payments, Advances, Maintenance, Reports, Administration. Empty folders have .gitkeep for source-control retention. Controllers remain in Web; no separate API application. Bootstrap 5.3.8 CSS/bundle/license are stored locally with pinned source metadata and a checksum-verifying restore script. The shared JavaScript module supports same-origin JSON requests, antiforgery headers for writes, cancellation and HTTP errors; it initiates no requests or business workflows.

The error controller preserves HTTP status codes and returns a neutral Razor error page or JSON ProblemDetails with a trace reference. Exception details are kept out of responses, including production. Existing logging configuration remains in appsettings. API contract folders remain empty until endpoint consumers and business rules are defined.

Reserved database folders: configurations, queries and migrations. Reserved Identity/authentication-delivery/media/configuration folders. Documentation covers API/database decisions/research/acceptance and local/hosting/backups. Toolchain/config/environment/secret-ignore/check scripts are present.

## Deliberately unimplemented

No domain entities, ApplicationUser/key decision, migrations, seed users, login/registration/approval, business services/repositories, business/API endpoints, product navigation/screens, file operations, financial behavior, notification delivery or deployment/provider automation. The DbContext has no entity model; no schema or database is created. The four role/Admin/correction/deduction TBDs remain open. Neutral Home/Index is scaffold verification only.

The SDK/compiler and Razor compilation provide C# type/build checks. dotnet format provides available code-format/analyzer checks. No TypeScript/ESLint/Stylelint stack is invented for this Razor foundation; Node parses every custom frontend JavaScript file. Unit and host integration tests validate foundation boundaries, local assets, provider configuration and error handling.
