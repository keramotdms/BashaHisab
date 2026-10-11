# Production frontend workflow increment

11 October 2026. Applies to the live authenticated MVC/static Blazor application, not `/design` or the offline prototype.

## Implemented

| Area | Production improvement |
| --- | --- |
| Billing | Indexed itemized charge fields retained; required rent amount; exact decimal total preview; first-day billing-month feedback; posting confirmation and cancel navigation |
| Payments | Bill outstanding amount shown and used as a browser input maximum; confirmation/rejection review prompts; decision-specific note validation; real server submission |
| Prepaid/deposit | Applied prepaid entry requires a bill reference in the browser; financial-entry review prompt; separate balances and server ledger rules retained |
| Tenancy | Clear rental-record navigation; activate/cancel/close confirmation prompts; existing lifecycle actions only |
| Inquiry | Readable message presentation preserving line breaks; character counts; close/reopen prompt; existing participant endpoints |
| Maintenance | Clear issue form, cancel route, useful empty state and readable history |
| Admin/accounts | Approval, enable/disable and role-change prompts without new permissions |
| Owner listings | Pause/close review prompts on existing lifecycle actions |
| Written agreements | Confirmation before accepting the displayed exact agreement |
| Navigation | Pagination preserves existing filters and context query values |
| Form feedback | Submission status, repeated-submit guard, bounded native dialogs, character counts and navigation back after errors |
| Presentation | Shared mobile form/table/history styles, touch targets, focus styling and reduced-motion support |
| Account forms | Native required fields, optional email format/length validation, password visibility controls, repeat-password feedback and secure invitation page layout |
| Drafts | Availability date requiredness follows the selected availability; at least one intended audience validated before submission |
| Listing images | Local file preview, 4,194,304-byte maximum feedback, JPEG/PNG type feedback, irreversible replacement/removal confirmations and unique reorder selection validation |
| Receipts | Print action and print layout using the existing immutable confirmed receipt fields |
| Editing recovery | Browser leave-page warning for changed property/unit/draft forms; no form values stored outside the current page |
| Review safety | Publication and Admin moderation confirmations; reporting-month first-day validation |
| Accessibility/recovery | Server validation summary focus, invalid-field markers, public error-page recovery links |
| Public photos | Enlarged listing photo viewer, previous/next controls, arrow keys, native Escape/focus restoration, missing-photo handling and responsive display |

## Submission integrity

`production-workspace.js` enhances native forms inside the authenticated workspace only. It does not fetch APIs, save form contents to browser storage, generate financial success messages or introduce demo records. Financial amounts are still validated against authoritative database balances on the server. The displayed bill sum uses integer cents to avoid floating-point rounding in the preview.

Confirmations use native `requestSubmit` with the original submitter. Hidden antiforgery, expected-version and idempotency fields and submitter command values remain intact. The repeated-submit guard is presentation protection, not a replacement for persistent financial deduplication. No command is automatically retried. Browser history restoration clears pending UI markers.

JavaScript is optional: original native forms and backend validation remain available without it. On invalid server results, the user can return to the previous screen or dashboard. This does not guarantee restoration of every browser's form values; no credentials or private notes are persisted for recovery.

## Verification

The standard check script covers build, formatting, JavaScript syntax, unit and integration tests. Added production Razor rendering tests ensure filter-preserving, encoded pagination and intact bill form antiforgery/indexed fields. Tests render input models without substituting persistence or authentication.

On 11 October 2026, `scripts/check.ps1 -SkipRestore` passed: build with zero warnings/errors, formatting, structure and JavaScript syntax checks, 286 unit tests and 214 integration tests. Sixteen opt-in live-SQL tests were skipped. The end-to-end test project currently contains no runnable tests. Account form rendering also verifies that password submission, return URL and antiforgery fields are retained.

Authenticated browser/mobile walkthrough and live interaction acceptance remain required. Current in-app certificate restrictions have prevented browser visual QA; rendering and syntax tests do not establish complete usability or accessibility compliance.

## Remaining backend dependencies

The normalization plan remains authoritative. Multi-capability assignment, phone verification, private NID/ownership review, Floors and structured amenities, bilateral tenancy reservations/notice/renewal/handover, normalized availability/search, saved listings/searches, notifications, listing reports/manual risk queues and account deletion need their respective services/schema/provider work before production screens can submit those commands. Email invitation delivery also remains unconfigured. Their `/design` interactions are still explicitly fictional.

Do not describe the production frontend as fully complete until those domains are connected and verified. The existing single-role backend's working actions are preserved by this increment; this does not finalize the normalized authorization or lifecycle model.

See [production frontend coverage audit](production-frontend-audit.md) for the service-backed screen inventory, normalized backend dependencies and release verification boundary.
