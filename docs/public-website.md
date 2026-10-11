# Public website

Implemented 6 October 2026 using the existing MVC application and static Blazor components. No new database entities, migration, separate frontend application, client circuit, tracking provider or business permission was introduced.

## Pages

- `/`: branded editorial homepage; location/budget search; up to six real eligible rental cards; tenant/landlord introductions; journey; FAQs; registration/login links.
- `/listings` and `/listings/{id}`: existing public browse and details, with public metadata.
- `/about`, `/how-it-works`, `/for-tenants`, `/for-landlords`: factual product and getting-started information.
- `/help`, `/contact`, `/rental-safety`: workflow explanations, configured contacts and practical safety reminders.
- `/privacy`, `/terms`, `/cookies`, `/accessibility`: current data practice, platform boundaries, essential cookies and accessibility statement.
- `/robots.txt`: public crawler guidance excluding private route groups. This is not authorization.
- `/sitemap.xml`: static public page URLs; available only when the approved HTTPS public origin is configured. Individual rental URLs are not currently enumerated.

Homepage listings use `IPublicListingService` and its existing Published/availability/date/occupancy eligibility and public DTOs. No generated image is a listing image. Empty results show a real empty state. An unconfigured database or SQL connection failure shows a feed-unavailable state while retaining the public information. Cancellation is not swallowed. No cached authenticated page or fake rental records are introduced.

## Contact and origin configuration

The approved operator name is BashaHishab. Email addresses and production URL are intentionally blank. ASP.NET Core configuration accepts these keys:

```text
PublicWebsite:OperatorName = BashaHishab
PublicWebsite:SupportEmail = (approved support address)
PublicWebsite:PrivacyEmail = (approved privacy address; falls back to support)
PublicWebsite:BaseUrl = (approved HTTPS origin, without path/query/fragment)
```

Use development user secrets or hosting configuration; `.env.example` is documentation, not an automatically loaded dotenv file. Example key-setting command, replacing the placeholder only after a value has been approved:

```powershell
.\scripts\dotnet.ps1 user-secrets set 'PublicWebsite:SupportEmail' '<approved-support-email>' --project src\BashaHishab.Web
.\scripts\dotnet.ps1 user-secrets set 'PublicWebsite:PrivacyEmail' '<approved-privacy-email>' --project src\BashaHishab.Web
.\scripts\dotnet.ps1 user-secrets set 'PublicWebsite:BaseUrl' '<approved-https-origin>' --project src\BashaHishab.Web
```

Malformed email or unsafe origins are not rendered. Canonical URLs are derived only from configured origin, never request Host. Query-filter pages are noindex/follow; account/workspace/error pages are noindex/follow. Contact has no submission form or invented mailbox. No consent or acceptance workflow was added to registration.

## Design and accessibility

Supplied logo is preserved. Evergreen/lime/paper colors, editorial Georgia headings, local system fonts, restrained panels and generous spacing extend the existing design. Desktop public navigation becomes a native Menu disclosure on narrow screens. The footer exposes all essential pages. Information pages have section navigation and readable line lengths. Native FAQs work without client scripting. Existing labels, keyboard focus, skip link, reduced motion and secure logout are preserved. No formal accessibility conformance certification is claimed.

## Editorial image

Generated using the **built-in imagegen mode** and stored at:

`src/BashaHishab.Web/wwwroot/images/editorial/home-corner.png`

Original generated output: `C:\Users\Betopia\.codex\generated_images\01a102dd-0fec-74c1-b3ae-5cb8a4ced879\exec-63c35132-d482-4a79-9312-74bc644372c8.png`.

Prompt:

> Create one premium editorial website hero photograph for BashaHishab, a Bangladesh home rental and tenancy ledger platform. Photorealistic-natural, landscape 3:2 composition. A warm, attainable urban apartment living corner, pale limewashed walls, large daylight window with a subtle balcony and soft out-of-focus midrise Dhaka-style urban greenery beyond, understated evergreen fabric chair, light wood furniture, a small green plant, woven natural textures. Morning light, quiet lived-in warmth, restrained composition, credible apartment rather than an expensive villa or luxury hotel. Architecture magazine quality, natural texture and imperfection, no people, no text, no logo, no watermarks, no UI, no fantasy skyline. Leave calm negative space near upper left for flexible cropping, keep main seating scene in center/right. This is illustrative brand imagery, not an actual advertised rental. Palette warm cream, evergreen, natural wood, restrained daylight. Output a single finished raster image.

The visible caption explicitly identifies it as editorial, not a property listing. Existing uploaded listing imagery and unavailable-image handling remain unchanged.

## Verification

- Build: zero warnings/errors.
- Unit tests: 286 passed.
- Integration tests with real development SQL configured: 209 passed; 2 older opt-in account/owned-unit tests remain skipped because their separate fixture inputs are not supplied.
- New coverage: anonymous information pages without SQL, honest homepage fallback, configurable contact/origin, unsafe-origin rejection, sitemap public-only URLs, private-page noindex, and real SQL homepage visibility including future availability and Hidden status.
- Existing structure/configuration, formatting and JavaScript syntax checks passed.
- Actual HTTPS responses: homepage, all 11 information pages and browse return 200.
- Visual review: desktop homepage/contact, native mobile menu and FAQ, 320px/390px overflow checks. No horizontal overflow; images loaded.
- In-app browser rejected the development TLS certificate. An ignored-artifact, GET-only loopback preview forwarded only anonymous public routes/assets to the existing server for visual inspection. It did not change application HTTPS settings or database data; it is stopped after verification. Screenshot: `artifacts/public-website/homepage.jpg`.
- EndToEndTests project remains an empty foundation; browser checks above were manual development checks.

## Before public deployment

Provide the public support/privacy contact and approved HTTPS origin. Operator review remains necessary for the published privacy/terms text and still-unfinalized operational-log/backup retention. These pages describe actual current practices and do not invent legal jurisdiction, guarantees, pricing, immediate erasure or regulatory compliance. Email provider selection and account-deletion implementation remain separate work.

Technical references: [Microsoft antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0), [OWASP authentication](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html), [W3C accessibility statements](https://www.w3.org/WAI/planning/statements/).

## Public design edition 02

The live public pages now have a scoped `public-website` visual layer: an editorial homepage image treatment, clearer search panel, neighborhood shortcuts using existing location filters, more legible rental cards, a labelled rental-record illustration, tenant/owner introductions and refined information-page typography. Browse explicitly explains the existing exact-count room filters; no normalized prototype filter semantics were introduced into the live backend.

The CSS changes apply to public documents rather than dashboard forms. Small-screen rules stack search and information layouts, enlarge form inputs/touch targets and remove the sticky contents sidebar. Real listing eligibility, empty/error states, image handling, authentication and all database relationships are unchanged. No sample listings or fabricated property-verification claims were added to the live website. The separate `/design` prototype and its exported ZIP are unchanged by this edition.
