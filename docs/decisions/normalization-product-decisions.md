# BashaHishab
## Final Product Decisions for Normalization

These decisions resolve the current product-level clarification questions.

Engineering may choose technical implementation details such as naming, DTO structure, indexes, service classes, endpoint organization, and internal patterns, provided the business rules below remain unchanged.

---

# 1. Capabilities and Staff

## Additional Tenant or Owner capability

A user has one account and one identity.

A user may initially register as either:

- Tenant
- Owner

Later, the same user may request the additional capability.

Example:

Keramot registers as a Tenant.

Later he becomes a property owner.

He should request Owner capability from the same account instead of creating a second account.

### Approval

Additional capability flow:

Requested  
→ Pending Review  
→ Approved  
→ Active

An authorized Admin may approve or reject the request.

For the MVP:

- Tenant capability may be activated after basic account/contact verification.
- Owner capability requires Admin approval and identity verification before the Owner can publicly list rental inventory.

A capability that has not been approved cannot be used for its protected actions.

---

## Staff permissions

Do not create a single Staff role with unrestricted access.

Staff access should be permission-based.

Possible permissions:

- Account management
- NID/identity review
- Property review
- Listing moderation
- Payment review
- Support
- Report review
- System administration

Super Admin controls Staff access.

Only Super Admin can:

- create Staff access
- change Staff permissions
- revoke Staff access
- assign administrative permissions

Staff members must not review or approve records involving themselves.

---

## Removing capabilities

Capability removal should be blocked if active business relationships depend on it.

Tenant capability cannot be fully removed while the user has:

- an Active tenancy
- a Confirmed future tenancy
- unresolved financial obligations
- unresolved contractual obligations

Owner capability cannot be fully removed while the user has:

- an Active tenancy as Owner
- a Confirmed future tenancy
- active/public listings
- unresolved payments
- unresolved property-related obligations

The capability may still be suspended where necessary.

Historical data must remain readable.

For example, after tenancy completion, the former Tenant may still access:

- old tenancy information
- bills
- payment history
- receipts
- deposit history

An Owner may still access historical:

- tenants
- tenancies
- payments
- receipts
- previous listings

Capability removal must never delete historical records.

---

# 2. Same-Person Relationships

A user with both Owner and Tenant capabilities cannot create a tenancy with themselves.

Example:

Keramot owns Unit A.

Keramot cannot rent Unit A to his own Tenant capability.

The system must block:

- self-tenancy
- self-inquiry on own property
- self-payment approval
- self-NID verification
- self-listing approval
- other workflows where the same human would act as both parties

Use the canonical User/Identity ID for this check.

Do not depend only on email or phone number.

---

## Duplicate human accounts

One human should have one canonical account.

If duplicate accounts are detected, do not automatically delete or merge them.

Process:

Suspected Duplicate  
→ Restrict sensitive conflicting actions if needed  
→ Admin Review  
→ Identify canonical account  
→ Review relationships and data  
→ Migrate compatible relationships  
→ Disable duplicate account  
→ Preserve audit history

Do not automatically merge:

- financial history
- tenancies
- payments
- NID records

without Admin review.

---

# 3. Verification

There are three separate verification concepts.

They must not be treated as the same thing.

## A. Contact verification

Required for:

- sending rental inquiries
- contacting Owners
- authenticated marketplace interactions
- sensitive account actions

Phone verification should be the main MVP method.

Email may also be verified if provided.

Public browsing does not require verification.

---

## B. Tenant NID verification

NID verification is required before a Tenant enters a confirmed tenancy.

The MVP will NOT use an external NID verification API.

Manual verification flow:

Tenant submits NID information  
→ Verification Pending  
→ Tenant physically meets Owner  
→ Tenant shows original NID  
→ Owner compares physical document with submitted information  
→ Owner selects verification result

Possible results:

- Verified
- Rejected
- Needs Review

Once successfully verified, the Tenant normally does not need to repeat NID verification for every new Owner.

Future Owners should see:

"Identity Verified"

They should not automatically receive or download the Tenant's NID files.

---

## Who can verify the Tenant?

For the MVP, the Owner involved in a legitimate rental process may verify the Tenant.

There must be a valid relationship before NID access is allowed.

Examples:

- active rental inquiry
- tenancy proposal
- agreed property viewing/rental process

An Owner cannot browse random Tenant NID records.

The Owner receives temporary, controlled access only when verification is needed.

Admin may also review verification records when required.

---

## NID evidence

The Tenant may submit:

- NID number
- NID front image
- NID back image

These documents must remain private.

They must not be sent through:

- public URLs
- email attachments
- downloadable marketplace links
- WhatsApp integration
- ordinary public storage

NID access must be:

- authenticated
- authorized
- temporary where practical
- audited

---

## One-time verification

Successful NID verification belongs to the User identity, not to one Owner or Property.

Example:

Keramot  
→ verified once through a legitimate rental interaction  
→ Identity Verified

Later another Owner sees:

Verified Tenant

The second Owner does not need to repeat the whole verification unless the verification status has expired, been revoked, challenged, or requires review.

---

## Ownership/property verification

Owner identity verification and property ownership verification are different things.

For MVP, do not claim official government ownership verification unless the platform actually has an authoritative verification source.

Property ownership verification may initially be:

- Admin-reviewed
- manually documented
- optional or required according to publication policy

Recommended MVP rule:

Owner identity verification is required before public listing.

Property ownership evidence may be manually reviewed before the first public listing of a Property.

Exact legally acceptable ownership documents should remain configurable and should not be invented by engineering.

---

## Data retention

Do not hard-code permanent retention for NID documents.

The system should support:

- configurable retention periods
- secure deletion
- verification history
- document deletion without deleting historical verification status where legally allowed
- access audit logs

The product should not infer legal retention requirements.

---

# 4. Contract Formation

A new tenancy should require both-party confirmation.

Do not allow the Owner alone to create and activate a tenancy without Tenant confirmation.

Recommended flow:

Draft  
→ Proposed  
→ Awaiting Other Party  
→ Confirmed  
→ Active

If Owner creates the proposal:

Owner has already confirmed their side.

Tenant must accept.

If Tenant initiates the tenancy request:

Tenant confirms first.

Owner must accept.

Admin approval is not normally required.

---

## Pending tenancy reservation

Pending or Proposed tenancies do NOT reserve the unit.

They remain nonexclusive.

Only a Confirmed future tenancy reserves the relevant date range.

Therefore several users may:

- inquire
- express interest
- receive proposals

but only one Confirmed tenancy may occupy the same date range.

---

# 5. Notice, Completion and Renewal

## Who can give notice?

Either Tenant or Owner may initiate notice where the tenancy terms permit it.

The system records:

- initiator
- notice date
- proposed EndDate
- reason if applicable
- acknowledgement status

---

## Does notice require approval?

Differentiate:

### Standard notice

The receiving party acknowledges it.

They do not necessarily have the ability to reject a legally valid notice.

### Mutual early termination

If both parties are agreeing to change the tenancy end date, both parties must confirm.

---

## Notice withdrawal

Before acknowledgement:

The sender may withdraw the notice.

After acknowledgement:

Changing or withdrawing it requires agreement by both parties.

The original notice remains in history.

---

# 6. Meaning of EndDate

EndDate means:

the final scheduled occupied day.

Example:

EndDate:
30 November

Earliest normal availability:
1 December

---

## Turnaround time

Support an optional turnaround period.

Example:

EndDate:
30 November

Turnaround:
2 days

AvailableFrom:
3 December

For MVP:

Default turnaround = 0 days

Owner may increase it where needed.

---

# 7. Tenancy Ending

Do not automatically assume the Tenant physically left when EndDate arrives.

At EndDate:

Active / Ending  
→ Handover Due

After actual handover:

Handover Due  
→ Ended

The unit becomes operationally vacant after confirmed handover.

However, the marketplace may advertise expected future availability before handover through Coming Soon.

---

# 8. Renewal

Renewal requires agreement by both Owner and Tenant.

A renewal cannot be confirmed if it overlaps an already Confirmed future tenancy.

If there are only:

- inquiries
- Draft offers
- Pending proposals
- Coming Soon listing interest

renewal is still allowed.

After renewal:

- future availability must be recalculated
- Coming Soon listing status may be removed
- matching notifications may be superseded
- affected users may receive an availability-change notification

Confirmed future tenancy has priority over a later renewal attempt.

---

# 9. Coming Soon

Yes, an occupied unit may have a future public offer.

This is allowed only when the system has trusted evidence that the unit is expected to become available.

Accepted triggers may include:

- valid EndDate
- accepted/acknowledged notice
- agreed termination
- fixed tenancy expiration
- confirmed expected vacancy

The Owner cannot arbitrarily mark an occupied property Coming Soon without a valid availability source.

---

## Coming Soon actions

Users may:

- view property details
- save the listing
- send inquiries
- express interest
- request a viewing through the inquiry system

They may also discuss future tenancy.

A Confirmed tenancy must not overlap the existing tenancy.

---

# 10. Publication and Moderation

## Property creation

Owner first creates the parent Property/House.

Mandatory information:

- Holding Number
- Property/House photos
- Location/address
- Number of floors
- Total flat/unit count

The system generates its own unique Property ID.

Holding Number alone should not be considered globally unique.

Duplicate checking may use:

Holding Number  
+ Location  
+ address information

---

## Unit creation

After Property creation:

Property  
→ Floor  
→ Flat/Unit

Owner can later add another Unit by selecting:

Existing Property  
→ Floor  
→ Flat/Unit

The Owner should not recreate building information.

---

## Admin review

Prepublication review is required for:

- the first public listing under a newly registered Property
- significant Property identity changes
- ownership/authorization changes
- suspicious or reported property information

Routine listing updates do not always require full Admin approval.

Examples:

- rent changes
- description changes
- availability updates
- ordinary listing content

may be updated without reapproval unless risk rules trigger review.

---

## Active offer slot

A Unit may have only one current rental-offer lifecycle.

The slot includes:

- Draft
- PendingReview
- Published
- Available
- ComingSoon
- Paused
- Hidden

An Owner cannot bypass Hidden or Paused status by creating another listing for the same Unit.

Terminal states such as Archived or Closed release the slot.

Keep:

Restore  
→ Paused

Do not automatically republish restored listings.

---

## Existing offers

Existing offers should be migrated carefully.

Potential duplicates:

→ identify canonical offer  
→ preserve historical records  
→ archive superseded duplicates  
→ send unresolved cases to Admin Review

Do not delete historical listings during migration.

---

# 11. Physical and Filter Semantics

## Building structure

Normalize as:

Property / House  
→ Floor  
→ Flat / Unit  
→ Listing

Property stores shared information.

Unit stores unit-specific details.

---

## Bedroom and bathroom rules

Remove the universal minimum requirement of:

1 bedroom  
1 bathroom

because it breaks:

- studios
- rooms
- shared accommodation
- alternative unit types

Validation must depend on unit type.

Example:

Studio:
0 separate bedrooms allowed

Room:
shared bathroom allowed

Whole flat:
normal bedroom/bathroom fields apply

---

## Search filter semantics

Bedroom and bathroom filters should use minimum matching.

Examples:

2+ Bedrooms  
2+ Bathrooms

not exact counts by default.

---

## MVP marketplace filters

Include:

- Location
- Rent range
- Property type
- Unit type
- Minimum bedrooms
- Minimum bathrooms
- Available by date
- Furnishing
- Parking
- Size range
- Floor
- Amenities

---

## Property-level amenities

Examples:

- Lift
- CCTV
- Security
- Generator
- Water supply
- rooftop access
- parking facility

Store these at Property level where shared.

---

## Unit-level details

Examples:

- bedrooms
- bathrooms
- balcony count
- floor
- size
- furnishing
- attached bathroom
- unit-specific amenities

These belong to Unit.

---

## Room descriptions

Owners may provide short structured descriptions for:

- Bedroom
- Bathroom
- Balcony
- Dining room
- Drawing/Living room

Example:

Bedroom:
3 bedrooms, including one master bedroom.

Bathroom:
2 bathrooms, one attached and one common.

Balcony:
2 balconies.

These descriptions support listing quality.

Important filterable information must still be stored as structured fields and not only as text.

---

# 12. Notifications and Matching

There are two notification categories.

## Transactional notifications

Examples:

- inquiry received
- inquiry response
- tenancy proposal
- tenancy confirmation
- notice submitted
- renewal request
- renewal confirmation
- bill issued
- payment submitted
- payment accepted/rejected
- maintenance updates

These are normally immediate.

---

## Marketplace notifications

Examples:

- new matching property
- property becoming available
- saved property's availability changing

These require user preferences.

---

# 13. Saved Search Matching

Do not notify every Tenant when a Unit becomes available.

Match against Tenant preferences.

Example:

Tenant wants:

Uttara  
৳20,000 to ৳30,000  
2+ bedrooms  
available by December 15

Unit:

Uttara  
৳26,000  
3 bedrooms  
available December 1

Result:

Match

---

## Date matching

For MVP use:

Available By Date

Example:

Tenant requires:
December 15

Unit available:
December 1

Match.

Unit available:
December 25

No match.

Avoid complex date scoring in MVP.

---

# 14. Notification Channels

MVP channels:

### In-app

Primary notification channel.

### Email

Used for:

- important transactional notifications
- optional marketplace digests

### SMS

Use only for:

- OTP
- important account/security events

Do not use SMS for ordinary listing notifications in MVP.

---

# 15. Notification Frequency

Transactional:

Immediate.

Marketplace matches:

In-app:
Immediate.

Email:

User preference:

- Instant
- Daily Digest
- Off

Recommended default:

Daily Digest.

---

# 16. Notification Deduplication

The system must prevent duplicate notifications caused by repeated background processing.

The same logical event should produce one notification per intended recipient.

Store appropriate status such as:

- Created
- Delivered
- Read
- Failed

Implementation details may be chosen by engineering.

---

# 17. Superseded Availability

Previously delivered notifications should not disappear.

Example:

Tenant receives:

"Flat A will be available December 1."

Later the existing Tenant renews.

The old notification remains in history but should display or link to the current state:

"Availability changed"

or

"This property is no longer expected to be available."

The current Listing/Tenancy state is always authoritative.

---

# 18. Conditional Feature Scope

## Saved Listings

IN MVP.

Registered users can save/bookmark listings.

NID verification is not required.

---

## Saved Searches

IN MVP.

Required for personalized availability notifications.

---

## Viewing Requests

DO NOT build a standalone scheduling/calendar module in MVP.

Use Rental Inquiry.

Inquiry types may include:

- General Question
- Interested in Renting
- Request Viewing

Later a dedicated appointment system may be added.

---

## Listing Reports

IN MVP.

Authenticated users may report listings.

Possible reasons:

- incorrect information
- duplicate listing
- no longer available
- suspicious listing
- inappropriate content
- other

Reports go to Admin moderation.

---

## Disputes

DEFER formal dispute management.

For MVP, unusual cases may be managed through Admin support/notes.

A formal dispute system requires separate rules and should not be created yet.

---

## Risk flags

LIMITED MVP.

Internal flags may include:

- suspected duplicate identity
- suspected duplicate Property
- repeated listing reports
- suspicious repeated registration
- suspicious Owner/Tenant behavior

No AI risk scoring is required.

Admin reviews flags manually.

---

## Ownership verification

IN MVP as a manual process.

Owner may submit property ownership/authorization evidence.

Admin reviews it.

Statuses may include:

- Not Submitted
- Pending
- Verified
- Rejected
- Needs Review

Do not call it government-verified unless an authoritative external service is actually used.

---

## Financial adjustments

DEFER advanced financial adjustments.

Do not allow arbitrary manual balance editing.

Any future adjustment should create an auditable ledger/transaction record.

---

## Multi-bill payment allocation

DEFER.

For MVP:

One payment submission is associated with one Bill/charge.

Architecture may remain extensible for future multi-bill allocation.

---

# 19. Key Migration Risk Resolutions

The normalization must NOT be implemented as a big-bang rewrite.

Use phased migration.

---

## Risk: unintended permission expansion

Mitigation:

Existing users must not automatically receive new capabilities.

Map existing roles explicitly.

New capabilities require controlled migration or approval.

Default to least privilege.

---

## Risk: private NID or Tenant information leakage

Mitigation:

- NID stored privately
- no public URLs
- no permanent Owner downloads
- authorization required
- verification access linked to legitimate rental workflow
- access auditing
- existing Tenant information reviewed before migration

---

## Risk: exposing hidden future offers

Mitigation:

Existing future-dated records remain hidden unless they explicitly qualify under the new Coming Soon rules.

Migration must never automatically publish an existing future property solely because it has a future date.

---

## Risk: losing Hidden/Closed history

Mitigation:

Map historical states instead of overwriting them.

Preserve:

- old status
- transition date
- moderator
- reason
- historical listing record

Do not convert all old statuses into one generic state.

---

## Risk: contradictory availability during renewal

Mitigation:

Availability changes must run through one authoritative tenancy/availability service.

Renewal and future-tenancy confirmation must use concurrency protection.

A Unit cannot simultaneously be:

confirmed occupied through a renewed tenancy

and

confirmed reserved by another overlapping tenancy.

The operation that conflicts must fail and require resolution.

---

## Risk: duplicate notifications

Mitigation:

Use logical event deduplication.

Repeated jobs must not generate repeated identical notifications.

---

## Risk: altering financial identity

Mitigation:

Do not replace or mutate historical payment identities during normalization.

Preserve:

- Payment IDs
- Bill relationships
- receipt references
- payer
- payee
- approval records
- historical balances where required

New normalized structures should reference existing financial history rather than rewriting it destructively.

---

# 20. Migration Strategy

Implement normalization in phases.

Recommended order:

### Phase 1
Identity, capabilities and permissions

### Phase 2
Property → Floor → Unit normalization

### Phase 3
Listing lifecycle and duplicate prevention

### Phase 4
Tenancy confirmation and occupancy rules

### Phase 5
Notice, EndDate, handover and availability

### Phase 6
Coming Soon and marketplace behavior

### Phase 7
Saved Search and notifications

### Phase 8
Manual NID verification

### Phase 9
Admin operations/moderation improvements

### Phase 10
Historical cleanup and compatibility review

At every phase:

- preserve working functionality
- migrate existing data safely
- test permissions
- test historical records
- test rollback/recovery where practical
- verify that financial relationships have not changed unexpectedly

Do not remove existing working behavior until its normalized replacement is fully implemented and verified.

---

# Final Source-of-Truth Rules

The system should follow this hierarchy:

User  
→ Identity  
→ Capabilities

Owner  
→ Property  
→ Floor  
→ Unit

Unit  
→ Listing

Tenant + Owner + Unit  
→ Tenancy

Tenancy  
→ Occupancy

Tenancy ending information  
→ Expected availability

Expected availability + Listing publication state  
→ Marketplace visibility

Bills + Payments + Ledger  
→ Financial truth

Notifications  
→ Communication only

Notifications must never be treated as the source of current business state.

---

# Final Core Invariants

1. One person should have one canonical account.
2. One account may have multiple approved capabilities.
3. A user cannot create a rental relationship with themselves.
4. Property represents the parent building/house.
5. Floor and Unit belong under Property.
6. Holding Number assists uniqueness but is not the only identifier.
7. A Unit exists independently from its rental Listing.
8. One Unit may have only one current rental-offer lifecycle.
9. Pending tenancy proposals do not reserve inventory.
10. Confirmed future tenancies reserve their date range.
11. Overlapping Confirmed/Active tenancies are prohibited.
12. Tenancy controls occupancy.
13. Valid tenancy-ending information controls future availability.
14. EndDate means final scheduled occupied day.
15. Actual tenancy completion requires handover confirmation.
16. Coming Soon may exist while a unit is still occupied.
17. NID verification is manual in the MVP.
18. Successful NID verification normally happens once per User.
19. NID files must not be freely shared with Owners.
20. Owner identity verification and Property ownership verification remain separate.
21. Marketplace notifications go to relevant matching Tenants, not every Tenant.
22. Historical financial, tenancy and moderation records must survive normalization.
23. Restoring a Hidden listing returns it to Paused unless explicitly changed later.
24. Existing working functionality must be migrated incrementally, not replaced through a big-bang rewrite.