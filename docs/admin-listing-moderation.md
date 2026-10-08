# Admin listing metadata review and moderation

Implemented 5 October 2026 from PRD F12/rule 14/AC15, approved schema sections 6/18/19 and existing Identity, listing and media adapters. No schema/migration change, fake persistence, account-management change, new lifecycle state, private-inquiry access or financial/tenancy workflow was introduced.

## Supported moderation

| Current state | Admin command | Result |
| --- | --- | --- |
| Published | Hide | Hidden |
| Paused | Hide | Hidden |
| Hidden | Restore | Paused, after checking matching latest Hide history |

Draft and Closed are not actionable through these commands; repeated Hide/Restore and unsupported states are conflicts. Restore never publishes, restores an old publication state, reopens Closed or bypasses Draft publication. Its latest listing moderation event must be Hide → Hidden from Published or Paused. Missing/inconsistent history, including Hide from Draft/Closed, blocks restoration rather than silently reviving an invalid lifecycle. The checks preserve the existing lifecycle and do not create new states or restore-to-Published permissions.

Only a currently Approved, Enabled Admin authorized by **Admin.ListingModeration** may list/review listings, view listing moderation history or execute commands. Role/account/security-stamp validation runs in both policy and service boundaries. Owners/Tenants cannot use Admin review or moderation, and Admin receives no listing edit/publish/owner-media-management bypass.

Both commands require a nonblank **Reason**, bounded to the existing NVARCHAR(500) schema field, and the displayed eight-byte RowVersion encoded as ExpectedVersion. Reason text is preserved, stored on each new moderation event and Razor encoded. Request contracts cannot set owner, actor, status, unit, timestamps or moderation history.

## Review and history boundaries

Admin list/detail screens review listing title, description, state, advertised BDT rent, availability/date, property/unit labels, owner display name, approved location/unit attributes, audiences and ordered public images. The detail's state/content and review version use one query projection. No credentials, owner contact details, tenant profile, tenancy/financial records, inquiry messages or storage paths are projected. Admin reviews public listing metadata across states even when the public detail route is ineligible; this is a separately protected operation.

Each successful Hide/Restore appends a listing-targeted **moderation_history** event: ListingId, ModeratorUserId, Action, Reason, previous/new status and UTC OccurredAt. Existing events remain untouched. The same event records the moderation lifecycle transition. The approved listing_activity event vocabulary does not include Hide/Restore; no duplicate Paused event is fabricated with an invalid Hidden predecessor. Account moderation events stay separate and are excluded by the listing-targeted query.

An Admin-only, listing-specific paginated history screen shows event actor/reason/time and state transitions. It is not a universal audit browser. The owner’s existing scoped listing lifecycle detail shows only the latest Hide reason while currently Hidden, as required by AC15. Owner projection does not expose moderator IDs, internal event metadata, account moderation history or reasons from other listings. Public DTOs/pages do not show moderation reasons/history.

## Services, transactions and concurrency

Application.Administration contains IListingModerationService, request/result/review/history contracts and pure ListingModerationRules. Infrastructure.Persistence.ListingModerationService implements the real EF adapter, registered as scoped. Read lists/history use deterministic bounded pagination: defaults 1/25, page size 1–100, safe offsets; listings by Id and history by descending OccurredAt/Id. No unapproved filter/sort dimension or fictional results are added.

Commands locate the target, open an explicit Serializable transaction, re-read Admin approval/enabled/role and revalidate the actual authenticated actor/security stamp. They lock Unit then Listing using parameterized UPDLOCK/HOLDLOCK queries, matching publication/owner lifecycle and future Active-tenancy writer order. Under those locks they revalidate current status and ExpectedVersion and, for Restore, the latest target-specific moderation event.

Only listing Status changes. Status plus the new moderation event save/commit atomically. PublishedAt, description, availability, audience/image records and prior history remain intact. No inquiry/thread, tenancy, account, financial obligation or image visibility is changed. Restore to Paused requires no invented vacancy prerequisite because it cannot make the listing public; it cannot publish an occupied unit.

Rowversion conflicts return 409; invalid input 400; repeated/unsupported/history-inconsistent transitions 409; missing target 404. Transaction disposal rolls back uncommitted changes. Other SQL errors/deadlocks/ambiguous commits use sanitized error handling, without blind retries or fake success. Existing serialized writers coordinate through Unit → Listing and EF RowVersion; actual concurrency/lock behavior remains pending live SQL evidence.

## MVC and screens

Consumer: the existing MVC browser, with no new JSON/external consumer or separate API service.

| Route | Method / purpose |
| --- | --- |
| /admin/listings | GET Admin listing metadata review list. |
| /admin/listings/{listingId} | GET read-only metadata, ordered images, current version and eligible action forms. |
| /admin/listings/{listingId}/history | GET listing-specific paginated moderation history. |
| /admin/listings/{listingId}/hide | POST ExpectedVersion + Reason. |
| /admin/listings/{listingId}/restore | POST ExpectedVersion + Reason. |

All routes require Admin.ListingModeration, use no-store responses and POSTs use the existing global antiforgery filter. GET cannot moderate. Success redirects to the Admin detail with encoded confirmation; invalid/conflicting commands show failure feedback and a link to review current listings. Hidden details offer Restore with an explanation that the resulting state is Paused; backend history/state checks remain authoritative. The shared account-status navigation links approved Admins to listing review; existing account-management services/actions are unchanged.

Public browse/search/direct details continue to share Published + Available + effective Asia/Dhaka date + vacancy eligibility. Hidden and restored Paused listings remain excluded; ineligible direct details return the existing 404. No response already delivered before a transition is retroactively removed. Active image URLs remain independently public under C11; no new media authentication rule or deletion is introduced by moderation.

## Verification and pending SQL evidence

Offline tests cover transition/repeated-state boundaries, Admin-only approval/enabled authorization, both mandatory reasons/bounds, stale/malformed versions, restore provenance, preserved Hide plus appended Restore event, Paused/Hidden nonpublic visibility and minimal contracts. Integration/component checks use real framework registration, anonymous challenges, POST-only routes, global antiforgery/policy, actorless denial before SQL, parameterized Unit/Listing locks, metadata/audience/image query translation and target-scoped history/owner-reason privacy. Existing public predicate and model/snapshot tests remain in the suite. No fake provider/store or successfully simulated database write is used. Razor compilation is checked by build; browser end-to-end tests remain absent.

Live SQL/authenticated-browser acceptance remains pending:

1. Successful Hide/Restore commits exactly one new event with state; old history and listing/media/availability data remain intact.
2. Repeated/concurrent same-token and mixed owner/Admin transitions reject stale state without duplicate history; event/save/constraint failures roll back.
3. Admin disable/security/role races and actual Unit/Listing lock order/isolation/deadlock rollback.
4. Owner/Tenant/anonymous/disabled/Pending Admin denial, antiforgery, guessed targets and overposting through actual authenticated routes.
5. Public browse/search removal/direct-detail 404 after Hide; Restore remains Paused/nonpublic; separately public images retain C11 behavior.
6. Owner sees only the relevant approved Hide reason, while full history remains Admin-only; encoded metadata/reasons, images, pagination and failure messages render correctly.

No database environment, SQL instance, migration or application seed was installed/provisioned/applied/contacted. The six genuine business gates remain unchanged: landlord-created credentials, tenant lookup/privacy, Pending/Closed tenancy permissions, unavailable-listing inquiry eligibility, access after role changes and payout warnings. Next implement the confirmed read-only Admin system overview/account and record counts; keep affected inquiry/tenancy/financial workflows gated.

Final checks on 5 October 2026 passed: locked restore, structure/configuration, Release build with zero warnings/errors, formatting and JavaScript syntax. Tests: 249 unit + 121 integration passed (370 total), with two live-SQL cases skipped. The increment adds 27 unit and eight database-free integration cases; no executed SQL or browser end-to-end evidence is claimed.
