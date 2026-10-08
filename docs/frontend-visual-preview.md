# Frontend visual preview

Review edition: 9 October 2026.

This is an isolated presentation of the normalized product direction in `decisions/normalization-product-decisions.md`. It uses the existing ASP.NET MVC host and static Blazor components. It does not replace the working application, change authorization, access SQL, or implement the normalized backend.

## Open and share

Run the usual Development server, then open `https://localhost:7143/design`.

```powershell
.\scripts\dotnet.ps1 run --project src\BashaHishab.Web --configuration Release --launch-profile https
```

While that server is running:

```powershell
.\scripts\export-design-preview.ps1
```

The export creates `artifacts/design-preview/BashaHishab-design-preview.zip`. Extract the complete ZIP and open `index.html`. All assets are included; no server, database, login, CDN or external fonts are required. Localhost URLs work only on the computer running the server. Generated artifacts are already ignored by Git; the reproducible sources and export script belong in Git.

## Screen coverage

The atlas links 59 screens, plus its own index (60 exported HTML pages):

| Perspective | Screens | Coverage |
| --- | ---: | --- |
| Public | 13 | Landing, marketplace, four illustrative offer details, how it works, help, contact, draft privacy/terms, sign-in and registration designs |
| Tenant | 15 | Overview, rental, proposals, bills, payments, receipt, deposit history, maintenance, inquiries, saved homes/searches, notice/renewal, notifications, verification, account |
| Owner | 19 | Overview, portfolio and property detail, creation wizard, listings, tenants, tenancies and detail, proposals, notice/renewal, bills/payments, deposit history, payout attention, maintenance, inquiries, verification, notifications, account |
| Admin | 12 | Operations overview, accounts/capabilities, identity and property authorization reviews, SuperAdmin-only permission design, listing moderation, reports, manual flags, payment review, payout attention, history, account |

## Interactions and boundaries

- Sample marketplace filtering supports location, rent, minimum rooms, date, unit/property type, size, floor, furnishing, parking and amenity.
- Guided creation has four steps with browser validation, back/forward navigation and a review summary.
- Record tables filter visible examples. Save and notification controls change only the current page appearance. Reload resets them.
- Preview action dialogs explain the intended connected operation. They never claim that a real payment, approval, message or record was saved.
- Credential and private-document inputs are unavailable. No real account details or documents are loaded. Examples are labelled fictional on every screen.
- Staff permission controls explicitly represent the SuperAdmin perspective, not blanket Admin authority.
- Financial, lifecycle and verification screens are representative review states, not complete production forms or validation implementations. Handover authority and any unsettled backend decisions remain unimplemented.
- Policy copy is visibly a draft for review, not a final legal policy. Support email and public URL remain undecided/configurable.

## Design system

Existing BashaHishab logo, forest green, light lime accents, warm neutral backgrounds, restrained borders and serif editorial headlines. Role navigation groups shared domains around each person's work. Responsive breakpoints cover narrow screens, collapsible workspace navigation, stacked forms, card grids and locally scrollable tables. Focus indicators, a skip link, native dialogs, labelled inputs and reduced-motion styling are included.

Architecture illustrations and the existing editorial interior are marked illustrative, not real property photography.

## Validation and limits

- Release build: passed, zero warnings/errors.
- Existing structure and formatting checks: passed.
- Unit tests: 286 passed.
- Integration tests: 210 passed, 16 existing live-SQL tests skipped.
- New integration coverage visits every preview page anonymously, checks fixture/noindex labels and validates that navigation stays inside the preview; unknown screens return 404.
- Preview JavaScript syntax: passed.
- Export: all 60 pages fetched successfully and every local asset/navigation reference resolved.
- Browser visual/mobile and click-through QA remains pending: the in-app browser rejected the local HTTPS certificate, and its URL policy does not permit opening the offline file directly. No certificate checks were disabled. Automated rendering/link checks are not a substitute for visual QA.

Next: review this visual edition in a regular browser, refine layouts and interactions, then connect approved screens to normalized services incrementally. Do not treat sample presentation fixtures as production persistence.

## Interactive edition

The prototype now uses browser session storage under `bashahishab-design-v2` for fictional saved-home selections, sample replies and creation drafts. These survive navigation/reload within the demo tab; Reset demo clears them. Storage is optional: browsers that prohibit it still support the current page interactions. No application API or database is involved. Use fictional text only.

Added validated demo review/payment/refund forms, inline decision feedback, sample maintenance creation, conversation replies, catalogue sorting, saved-home shortlist and draft restoration. The creation wizard supports up to four removable illustrative photo slots and a final review outcome. Actual file uploads, authentication, document collection and financial effects remain unimplemented. Some secondary controls still explain the planned workflow rather than simulate a full flow.

Mobile improvements include bottom shortcuts, a collapsible workspace menu, touch targets, 16px form inputs, smaller-screen detail stacking and bounded scrolling dialogs. Browser screenshot/mobile verification remains pending because of the previously reported certificate/browser-policy limitation; responsive CSS and automated rendering checks alone do not establish visual correctness.
