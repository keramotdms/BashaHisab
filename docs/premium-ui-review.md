# Premium UI review and implementation plan

## Red-team findings

Two independent reviews examined the visual identity and day-to-day usability of the current interface against the supplied brief.

| Finding | User impact | Implemented response |
| --- | --- | --- |
| Generic house mark and teal palette ignore the supplied identity | Product lacks a recognisable brand | Exact supplied logo, evergreen/ink, warm paper and restrained lime accents |
| Equal-weight cards, shadows, icon tiles and repeated destinations | Everything competes for attention | Compact metric band, divided task rows, plain record lists and selective panels |
| Large decorative house delays public search | Search requires unnecessary visual scanning | Short editorial hero, search anchor and functional search panel |
| Navigation/table metadata is too small | Daily use is tiring, especially on mobile | Essential metadata at 13–14 px; body around 16 px; visible action labels |
| Mobile action label uses zero font size | Users lose the meaning of a row action | Restore visible labels, wrap rows and use expandable workspace navigation |
| Unavailable deletion workflow competes with working settings | Implies a capability that cannot be used | Secondary expandable policy with explicit unavailable label |
| Raw byte counts and implementation language reach ordinary users | Interface feels unfinished and technical | Human-readable image limits and concise capability explanations |
| Every form has an undifferentiated field stack | Users must discover the structure themselves | Property identity/location and unit/rent/space field groups |

## Design system

- Identity: reuse the supplied PNG without recolouring, cropping or redrawing it. Keep clear space and an accessible text alternative. Store as `wwwroot/brand/bashahishab-logo.png` and render through `BrandLogo.razor`.
- Palette: ink `#17220F`, evergreen `#173D2A`, dark evergreen `#0E281C`, warm paper `#F5F5EF`, white, muted text `#596553`, divider `#D9DED2`, lime `#B8EB39`.
- Lime is a restrained accent on dark surfaces and small functional highlights. Primary buttons use evergreen with white text. Lime is never small body text on white.
- Typography: local system sans-serif for workflows and data, Georgia for limited public/auth editorial headings. No external font provider. Tabular numerals for rent and totals.
- Spacing: consistent 12/16/20/24/28/32 px rhythm. Modest 5–10 px radii. Shadows only where a floating menu needs separation.
- Hierarchy: one leading action per work section; compact supporting counts; task and record rows carry the useful information. No fake charts, payments, notifications or recent activity.
- Accessibility: visible focus, skip link, semantic headings, labelled fields, text statuses, 44 px target height for key controls and reduced motion. Tables keep their own responsive scrolling.

## Delivery sequence

1. **Completed:** supplied brand, tokens and reusable shell.
2. **Completed:** public discovery, rental cards/details and account access visual system.
3. **Completed:** task-oriented role dashboard presentation, quiet metric bands and account/settings separation.
4. **Completed:** form grouping, image consequences, mobile navigation and readable action labels.
5. **Verification:** run existing checks, render tests, and read-only public/account browser checks. Inspect mobile overflow at a 390 px viewport. Authenticated workspace end-to-end browser acceptance remains a separate check requiring an authenticated session.
6. **Next design iteration:** validate each implemented workflow with real owner/Admin/Tenant use, then add approved financial/tenancy workflows with the same system when backend permissions and business decisions are complete.

## Scope and quality gate

The supplied prompt is a visual/product-quality brief. Its examples of property managers, charts, income, notifications, payments, tenant drawers and documents do not authorize new roles, APIs, business rules or fabricated data. Existing MVC routing/forms and static Blazor components remain. No database schema, migration or account records change in this redesign.

Acceptance: recognisable brand; understandable screen purpose within ten seconds; visible next action; no page-level horizontal overflow at mobile widths; keyboard-reachable navigation and forms; no misleading metrics or inactive actions presented as working features. Premium quality comes from clear hierarchy and precise execution, not extra dashboard widgets.

Verification outcome: build/format/structure/JavaScript checks passed, 414 tests passed and four opt-in SQL tests skipped. Read-only browser checks confirmed the supplied logo on login and discovery, readable public search and no page-level overflow at 390 px. The second red-team review identified a wrapped mobile menu alignment risk; right-aligning the menu and constraining its width addresses it. Authenticated owner/Admin dashboard visual acceptance and full accessibility validation remain pending; the code does not claim WCAG certification.

The repaired anonymous registration menu was also verified at 320 px: its visible bounds were x=40–285 px and document scroll width stayed within the viewport. Temporary viewport overrides were reset and no registration/login forms were submitted.
