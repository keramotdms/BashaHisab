# Owner listing images and public rendering

Implemented 5 October 2026 using PRD F11/C11, approved D03 decisions and schema section 8. No schema, migration or business requirement changed. The existing MVC browser is the only consumer; no separate JSON API, media provider or deployment was introduced.

## Requirements implemented

Only a currently Approved, Enabled Landlord may manage images belonging to their own listing through Unit → Property → Landlord. The client supplies listing/image targets, never ownership, storage keys, decoded format or account authority. Current Identity/security-stamp state is rechecked inside the database transaction. Admin and Tenant roles have no media management bypass. Image management does not publish a listing or alter availability.

JPEG and PNG only; files must be nonempty and at most **4,194,304 bytes**. The latest request's “2–4 MB” wording does not introduce a 2 MB minimum or override the previously approved exact maximum. A bounded server stream read enforces actual bytes independently of supplied filename, MIME and multipart length. [ImageSharp 3.1.12](https://www.nuget.org/packages/SixLabors.ImageSharp/3.1.12) detects the format and decodes pixels before storage. Invalid headers/content and unsupported formats are rejected. Original bytes are retained without editing, cropping or re-encoding. Decoder allocation is capped at 256 MiB as a technical resource guard; no new business dimension limit is introduced. Review the dependency's Split License before applicable production distribution.

Maximum four active images per listing. Positions are 1–4 and unique; removal compacts remaining positions consecutively. Reordering requires a permutation containing every current image ID exactly once. Captions are optional, at most 500 characters; whitespace-only input stores NULL, and nonblank text is preserved and Razor encoded. Replacement deletes the previous row/file and creates a new image ID at the same position. Active metadata uses the existing storage key, JPEG/PNG format, BIGINT byte size, order and database-generated UTC creation timestamp. No retained media history or unrelated activity event was added.

Public cards show the first ordered image; public details show all ordered images. Public image DTOs contain only ID, caption and display order. Keys, filesystem paths, account/private tenant data and internal image metadata are not exposed. The existing listing eligibility/privacy predicates still guard public browse and details. Under C11, an active image itself is public content: its image URL does not introduce an extra authentication or listing-visibility gate. Missing metadata/files return 404; missing/broken images display a neutral fallback. Image responses are no-store, use only image/jpeg or image/png, and set X-Content-Type-Options: nosniff.

## MVC routes and screens

| Route | Method / purpose |
| --- | --- |
| /owner/listing-images | GET paginated listing links owned by the current Landlord, including Published listings. |
| /owner/listings/{listingId}/images | GET owned album and upload/replace/remove/order forms. |
| /owner/listings/{listingId}/images/upload | POST multipart File and optional Caption. |
| /owner/listings/{listingId}/images/{imageId}/replace | POST multipart File and optional Caption; target must belong to this listing. |
| /owner/listings/{listingId}/images/{imageId}/remove | POST permanent removal. |
| /owner/listings/{listingId}/images/reorder | POST ImageIds in desired order. |
| /listing-images/{imageId} | Anonymous GET validated active image bytes or 404. |

Owner routes use Account.Landlord and global antiforgery on writes. Success redirects to album management; invalid uploads/forms return 400 with validation feedback, business/count conflicts return 409, foreign/missing resources return 404 and authorization failure uses the existing forbidden response. Unexpected database/storage failures use the existing sanitized error handling. No fake upload success or empty persistence result is returned. Multipart transport permits 5 MiB including form overhead; the individual image limit remains exactly 4 MiB.

The account screen links to the owner's paginated image albums; Draft details link to the relevant album. Upload, replacement, removal and complete reordering are available in the management form. Public pages use the shared image partial and an external error listener with an already-failed-image check. No inline script or client validation substitutes for server enforcement.

## Storage and transaction boundaries

Configure an absolute **Media__StoragePath** pointing to a dedicated persistent directory outside wwwroot. No storage directory or environment value is configured automatically. The application identity needs read/write/delete access; hosting request-size limits must permit the multipart transport allowance. Generated flat UUID keys avoid user filenames and traversal. Symbolic/reparse storage directories/files are rejected. Files are served through the metadata-aware MVC route, never a static-directory mapping.

Local development setup (6 October 2026): a missing `Media:StoragePath` caused media operations to fail. This workspace now uses the ignored `.tools/media` directory, configured through the Web project's Development user secrets. Read/write/delete access was verified with a temporary file that was removed; no images or database records were created. Restart the application after configuration changes. To configure another checkout from its root:

```powershell
$mediaDirectory = Join-Path (Get-Location) '.tools/media'
New-Item -ItemType Directory -Path $mediaDirectory -Force | Out-Null
./scripts/dotnet.ps1 user-secrets set 'Media:StoragePath' $mediaDirectory --project src/BashaHishab.Web
```

Do not delete the directory while stored local images are needed. Hosted deployment must configure its own persistent storage path and permissions; this local setting does not configure production.

Every metadata writer uses an explicit Serializable SQL transaction and a parameterized UPDLOCK/HOLDLOCK on the owned listing before reading its image count/positions. All writers use this same serialization anchor. Existing unique/check constraints reinforce count/position/key rules. Removal updates survivors in ascending order into vacated positions. Reorder follows the existing schema's documented delete/reinsert approach, preserving IDs, keys, captions and CreatedAt with controlled IDENTITY_INSERT in the same transaction; image files are untouched. This requires the approved SQL runtime principal to have the necessary listing_images permission. No privileges are granted by the application.

SQL and the filesystem cannot commit atomically. A local pending-operation journal records intent before moving files. Journals are isolated per listing, so recovery never parses another listing's unfinished write. Replacement/removal temporarily hold old bytes outside active storage; successful reconciliation permanently purges them. Failed pre-commit operations roll back SQL and recover old files from authoritative database references. After commit/rollback, recovery opens a fresh transaction, reacquires the listing lock and re-reads references so another writer's uncommitted files cannot be deleted against an unlocked snapshot.

Ambiguous SQL commits, cancellation and cleanup failures are surfaced, not retried blindly or reported as complete success. Journals remain for reconciliation on the next authorized mutation of that listing. Partial/malformed journals or unexpected filesystem content stop recovery and require operator inspection; there is no guaranteed power-loss atomicity, unattended repair job or automatic expiry. Pending bytes are temporary recovery material, not historical media retention. A successful response is sent only after required file reconciliation. Missing active bytes remain a 404/fallback until explicitly replaced; no image is fabricated.

## Verification and pending acceptance

Offline tests cover size boundaries without an invented minimum, four-image/replacement limits, actor approval/status/ownership, caption normalization, complete permutations, real decoder acceptance/rejection, public DTO privacy, real temporary-file commit/rollback reconciliation, public invalid-ID responses, owner GET/POST authorization, multipart limits, global antiforgery and parameterized owner-lock/public-image query translation. SQL translation is not live constraint/concurrency verification. No fake EF provider, repository, authentication store or image database was introduced.

Real SQL/storage acceptance remains pending: persisted metadata/default timestamps; max-four races; simultaneous replace/remove/reorder; foreign listing/image isolation; immediate slot uniqueness and IDENTITY_INSERT permissions; account-disable races; rollback/ambiguous-commit/file-failure recovery; public file responses/deletion; and authenticated/public browser rendering. Existing SQL tests remain opt-in. The database environment has not been installed, changed or contacted.

The six business gates remain unchanged: landlord-created credentials, tenant lookup/privacy, Pending/Closed operation permissions, unavailable-listing inquiry eligibility, access after role changes and payout warnings. No image implementation depends on choosing them. Next implement confirmed owner listing pause/close lifecycle rules before gated inquiry workflows.
