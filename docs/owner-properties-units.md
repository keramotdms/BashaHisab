# Owner property and unit creation/listing

Implemented from PRD F02/section 3, approved attribute decisions, schema sections 4–5 and existing authenticated actors/services on 5 October 2026. Uses the existing PropertyUnits module, real EF/Identity registration and unchanged properties/units mappings. No new schema, migration, database environment, fake persistence, ownership transfer, record deletion or unrelated business feature was introduced.

## Confirmed scope

- Approved, Enabled Landlords create properties and units and list only their own records. Flat Owner uses this same primary role. Admin is not an owner-role bypass; Pending accounts, disabled accounts, Tenants and anonymous users cannot perform owner operations.
- Property creation stores required Name ≤120, Address ≤255, Area ≤100 and CityTown ≤100. Location fields remain separate on Property. LandlordId comes from the current authenticated actor; requests cannot assign another owner.
- Unit creation uses an existing owned property, required UnitLabel ≤30 unique within that property, required DefaultRent ≥0 in BDT/DECIMAL(12,2), required Bedrooms/Bathrooms as integers ≥1, optional positive integer Size in square feet and optional free-text PropertyType ≤100. Approved INT storage bounds apply; no additional business maximum/type catalog is invented. More than two decimal places or a storage-overflow amount is rejected without rounding/truncation.
- PropertyType blanks/whitespace are preserved. The MVC field disables empty-string-to-null conversion explicitly and tests exercise the real binder. Optional Size may be absent; fractional integer fields/overflow are rejected at MVC binding.
- Unit occupancy is a read-only projection of an existing Active tenancy, using a correlated EXISTS query. Pending/Closed records do not establish Active occupancy. No tenancy changes, automated availability changes or occupancy input field exists. Tenant identities, private histories and financial records are not returned.
- Property/unit creation has no approved category-specific audit event; this feature does not invent a generic audit table or event. Existing CreatedAt is recorded in UTC. No historical receipt, tenancy, finance, account or moderation history is altered.

Here “listing” means private owner record lists. Rental advertisements, publication, public discovery, media, inquiries and availability workflows remain separate features.

## Contracts, authorization and persistence

Application.PropertyUnits adds IPropertyUnitService, list/query/response contracts and query/access validation alongside the existing creation validator. Controllers bind allowlisted fields; UnitForm has no owner/property ID field, and the parent ID comes explicitly from the route. The backend still validates that parent from authoritative storage.

Infrastructure.Persistence.PropertyUnitService is the real persistence adapter. Every property lookup/count/list is filtered by the current actor's LandlordId before projection/paging. Every unit query also verifies its parent property's owner. Missing and foreign-owner parent IDs return the same NotFound result, with no property metadata or units disclosed. No global property/unit list or unscoped unit detail endpoint is introduced.

Writes use explicit Serializable transactions. The service re-reads the account and revalidates current role/approval/enabled state and security stamp inside the transaction, discarding request-local tracked account state before the authenticated-context check. Unit creation re-reads the owned parent and validates the per-property duplicate-label query inside the same transaction. The existing SQL unique(PropertyId,UnitLabel) index remains final structural protection. Label comparison/duplicate lookup uses the same database column semantics as the index; no new trim/case normalization is added.

Save/commit must succeed before returning the generated identity. Failure paths roll back; unexpected database/lock/deadlock failures go through the existing sanitized error handler. The service does not fake success, create a substitute store, bypass constraints with raw SQL or blindly retry. Actual lock plans, query translation, concurrent duplicates, rollback and account-disable races remain live SQL verification work. Property names/addresses are not made unique by an invented rule.

Read queries use AsNoTracking, minimal DTO projections and deterministic Id pagination. Defaults: page 1, page size 25; accepted size 1–100 and an int-safe offset are technical query bounds. Account populations remain unbounded by those per-query limits. No search/filter/sort expansion is added. Occupancy is projected in the paged unit query, avoiding a separate lookup per unit. Counts and pages may reflect concurrent changes; no point-in-time reporting guarantee is inferred.

## MVC consumer and routes

Consumer: the same MVC browser. No JSON API, separate server or external consumer is needed for these forms/lists. All routes use Account.Landlord and no-store responses; state-changing forms retain global antiforgery validation and normal Razor encoding.

| Route | Method / contract |
| --- | --- |
| /owner/properties | GET; optional Page/PageSize, paginated own-property list. |
| /owner/properties/create | GET form; POST Name, Address, Area, CityTown. Owner is server-derived. |
| /owner/properties/{propertyId}/units | GET; optional Page/PageSize; owned parent and paginated own units/derived occupancy. |
| /owner/properties/{propertyId}/units/create | GET owned-parent form; POST Form.UnitLabel, Form.DefaultRent, Form.PropertyType, Form.Bedrooms, Form.Bathrooms, Form.Size. Route ID is authoritative request target, not permission. |

Success redirects to the owned unit list after commit. Invalid input/query gives 400; a validated duplicate unit label gives 409; absent/foreign-owner parent gives 404. Anonymous requests challenge to login and signed-in unauthorized requests use the existing access-denied flow. Malformed/out-of-range route values are rejected. Storage failures use sanitized errors; concurrent SQL constraint/deadlock behavior remains pending verification. No GET creates records, and there are no edit/delete/transfer/publish endpoints in this increment.

Screens: own-property table and create form; owned property's unit table and create form; pagination, empty states and validation summaries. The account-status page links Approved Landlords to their property list. No record lookup can bypass ownership through a direct parent URL, and validation-error rendering rechecks ownership before displaying parent metadata.

## Verification boundaries

Pure unit tests cover role/approval/enabled gates, foreign-owner context, required text/lengths, rent amount/precision bounds, optional fields and preserved text, positive whole numbers, per-parent label duplication, request allowlists and query bounds. Offline integration tests cover real DI, anonymous route challenges, route policy/antiforgery metadata and real MVC binding of prefixed fields, including preserved blanks and rejection of fractional/overflow integers. The Release build compiles the Razor views. No fake EF provider, repository, authentication store or persistence result is used.

Live verification is pending for:

1. Two Approved Landlords create/list records; each sees only their own property/unit data.
2. Guessed foreign-owner parent URLs for GET/list/form/POST all expose no data and create no record; extra posted owner/property/occupancy fields grant no permission.
3. Generated PK/FK/rowversion/UTC fields and validated scalar values persist correctly; PropertyType blanks remain stable through the real form/store path.
4. Per-property duplicate labels are rejected, including concurrent inserts; the same label in a different property is valid under the existing key.
5. Occupancy projection reflects Active only, without exposing tenant identity or changing tenancies/listings.
6. Concurrent disable/approval/role/security changes cannot bypass in-transaction writer authorization; failures/deadlocks roll back without partial creation.
7. SQL query plans, pagination/count behavior and index use are checked against realistic record volume; authenticated browser/CSRF/IDOR acceptance is recorded.

Existing migration/model consistency tests remain applicable. No migration was generated because no model change was required. No database has been provisioned/applied/contacted for this feature and no authenticated browser acceptance is claimed.

Final checks on 5 October 2026: locked restore, project structure/configuration, Release build (zero warnings/errors), formatting verification and JavaScript syntax passed. 120 unit and 59 integration tests passed (179 total); two live-SQL tests were skipped. The end-to-end project remains empty. This increment adds 22 unit and 15 database-free integration cases; passing these does not substitute for the live verification matrix above.

## Remaining decisions and next feature

Unchanged genuine gates: landlord-created credentials; tenant lookup privacy/association eligibility; Pending/Closed operations; unavailable-listing inquiry eligibility; access after role changes; payout warnings. This feature does not resolve them or introduce affected workflows.

The subsequent [Draft listing increment](owner-draft-listings.md) prepares creation and private content management for owned vacant units. Next implement owner publication eligibility and lifecycle/history, followed by public discovery. Keep unresolved inquiry behaviors gated and verify Identity/Admin/property/listing transactions on real SQL before acceptance.
