# BashaHishab: Product Requirements Document

**Version:** 1.0, revised 1 October 2026 (rental listings, inquiries, and .NET stack)  
**Date:** 1 October 2026  
**Project type:** Software Development II (Database Programming) group project  
**Proposed stack:** C#, ASP.NET Core MVC, Razor Views, Entity Framework Core, SQL Server, HTML, CSS, JavaScript, Bootstrap, Git and GitHub  
**Team:** Two students  
**Status:** Draft for user interviews and instructor review

## 1. Product summary

BashaHishab is a web application where property and flat owners can advertise available units, prospective tenants can discover them and contact the owner, and both parties can manage the resulting tenancy. It maintains a shared record of units, tenancies, monthly charges, manual payment claims, prepaid rent, refundable security deposits, and repair requests. A tenant can submit a payment claim, but an owner must confirm it before the system records a settled payment or issues a receipt.

This is a database-centered academic prototype, initially demonstrated with fictional contextual sample data and consenting interview participants. It does not collect money, integrate a payment gateway, adjudicate disputes, or guarantee that a payment reference proves a transfer occurred. A gateway is a future expansion possibility.

### The problem

For some renters and small landlords, finding an available flat requires scattered posts and repeated calls; monthly charges, advance adjustments, and repair conversations may then be recorded separately or verbally. This can make it hard to find a suitable vacant unit, contact its owner, or later answer: What was charged? What was actually paid? How much advance remains? Who reported a repair? The team must verify these problems through local interviews rather than assuming they apply to every renter.

### Proposed value

| User | Value |
| --- | --- |
| Landlord / flat owner | Publish their available units, respond to inquiries, and see occupancy, outstanding bills, confirmed payments, advance balances, and open repairs. |
| Prospective or current tenant | Find a unit and contact its owner; once in a tenancy, see charges and receipts, submit payment details and repair requests, and review a dated history. |
| Admin | Manage accounts, inspect operational counts, and hide inappropriate listings without altering financial history. |

## 2. Goals and success criteria

1. Record a complete rental lifecycle from vacant unit to active tenancy to move-out.
2. Generate monthly rent and utility charges with an explainable balance.
3. Distinguish a tenant's payment submission from a landlord-confirmed payment.
4. Record prepaid rent and refundable deposits separately; apply prepaid rent to bills without silently changing historical payments.
5. Give both parties visibility into repair status and its update history.
6. Let an owner publish a vacant unit and exchange inquiries with interested tenants without a paid communications service.
7. Demonstrate normalized tables, foreign keys, constraints, joins, transactions, and useful reports in SQL Server. EF Core handles routine persistence; showcase meaningful SQL queries and constraints explicitly for the database programming course.

**Academic demo success:** Using seeded sample data, a reviewer can complete the listing-to-inquiry-to-tenancy journey and the existing billing, payment, advance, repair, and move-out journeys in section 7. Balances and receipts remain correct after corrections, duplicate actions are rejected, and users cannot access another owner's or tenant's private records.

## 3. Users and permissions

| Role | Allowed scope |
| --- | --- |
| Landlord / flat owner | The same owner role can represent a whole property or one flat. Create their own property and unit, publish and manage a listing for a vacant unit, reply to its inquiries, create tenancies, post charges, review payments, manage advances and repairs, and view reports. |
| Prospective or current tenant | Browse published listings; once signed in, inquire and read or send messages in their own threads. For their own tenancies, view bills, receipts, and repairs; submit payments and repair requests. |
| Admin | Activate or deactivate accounts; view system-wide counts and account records; hide or restore listings after review. No permission to impersonate an owner, read private inquiry messages by default, confirm payments, or rewrite posted financial records. |

**Access rule:** A person can have a landlord or tenant account in the prototype. Published listing details are visible to visitors; writing an inquiry requires a tenant account. Every private request must check both the signed-in role and ownership of the specific listing, inquiry, property, or tenancy. A direct URL must not bypass that check. An owner is the landlord role in the database; flat owners do not need a separate role.

## 4. Scope and priorities

### P0: Required working version

| ID | Feature | Requirement |
| --- | --- | --- |
| F01 | Accounts and login | Email or phone identifier, password login, logout, password hashing, and role-based access. Admin may create or approve demo accounts. |
| F02 | Property and unit records | Landlord creates a property and its units, with unit label, default rent, and vacant or occupied state derived from tenancy records. |
| F03 | Tenancy records | Landlord assigns one tenant to one unit with start date, agreed rent, billing day, and separately recorded prepaid rent and refundable deposit. Only one active tenancy is allowed for a unit at a time. |
| F04 | Monthly billing | Landlord generates one bill per tenancy per billing month, containing rent and optional itemized utilities or service charges. The tenant sees the total, due date, and outstanding amount. |
| F05 | Payment review | Tenant enters amount, payment date, method (cash, bank, or mobile financial service), and optional reference. Landlord confirms or rejects it with a note. Confirmation updates the outstanding balance. |
| F06 | Receipts and history | A read-only receipt view is available only for a confirmed payment, showing receipt number, tenancy, amount, method, confirmation date, and relevant bill. Both parties can see the history. |
| F07 | Separate advance ledgers | Landlord records prepaid rent received, applied to a bill, or refunded in one ledger; refundable deposit received or refunded in another. Both parties see each balance. Deposit deductions, if demonstrated, require a dated move-out reason and do not silently pay monthly bills. |
| F08 | Maintenance | Tenant opens a request with category, description, and date. Landlord changes status through Open, In Progress, and Resolved, recording dated updates. |
| F09 | Dashboards and reports | Landlord sees occupancy, bills due, confirmed collections by month, advance balances, and open requests. Tenant sees their own current balance and activity. Admin sees account and record counts. |
| F10 | Publish rental listing | Owner creates a listing only for their own vacant unit, with title, description, address/area, monthly rent in BDT, available date, relevant unit details, and optional images. Save as Draft, publish, pause, or close. |
| F11 | Find and inquire | Visitors or tenants browse published, available listings, search by location and filter by rent. Signed-in tenants open a listing and start a private in-app inquiry; owner and tenant exchange dated messages and may close the thread. |
| F12 | Basic listing review | Admin can view listing metadata and hide or restore an inappropriate listing with a recorded reason; hidden listings disappear from discovery. |

### P1: Add only after P0 works

- Utility meter readings, with previous and current reading, rate, and automatically calculated charge.
- Printable monthly statement and move-out settlement summary.
- Search and filters for properties, tenants, billing periods, and payment statuses.
- A correction flow using reversal or adjustment records rather than silently editing confirmed transactions.
- Rich listing filters, saved listings, report-listing form, multiple image ordering, inquiry notifications, and appointment scheduling.

### Outside this course version

Payment gateway integration, automatic verification of bank or mobile payments, paid SMS, WhatsApp integration, AI, identity or property-title verification, legal document generation, legal advice, and native mobile apps. A gateway may be considered for a future version. Receipts are application records, not a substitute for whatever signed documentation the parties may require.

## 5. Core business rules

1. **Occupancy:** A unit can have many historical tenancies but at most one active tenancy. Closing a tenancy makes the unit available for another tenant.
2. **Billing:** Each active tenancy has at most one bill for a given billing month. A bill contains separately stored charge lines; its total is the sum of those lines.
3. **Historical terms:** The agreed rent on a tenancy is stored independently from the unit's current default rent. Changing the unit default must not change past bills.
4. **Payment states:** Submitted, Confirmed, or Rejected. A submitted payment does not reduce the bill balance. A rejection requires a reason; a rejected submission can be replaced by a new one.
5. **Confirmation:** A payment cannot be confirmed twice. Confirming it and allocating it to a bill must succeed or fail together in one database transaction. The sum allocated to a bill cannot exceed its unpaid balance.
6. **Receipts:** A unique receipt number is assigned once on confirmation. The receipt must show what the system confirmed, and must not be generated for a submission alone.
7. **Advance distinction:** Prepaid rent and refundable security deposits have separate ledgers and balances. Applying prepaid rent to a bill reduces both the prepaid balance and bill outstanding in one transaction. A deposit never automatically pays an ordinary monthly bill. Neither balance can become negative.
8. **Statuses:** Bill status is derived from its outstanding amount and due date where practical: Unpaid, Partially Paid, Paid, or Overdue. Maintenance updates retain who made the change and when.
9. **Corrections:** Posted or confirmed financial records are not silently deleted. In P0, the team can restrict corrections to an admin-supervised documented adjustment, or demonstrate reversals if time allows. The implementation must explain which behavior was chosen.
10. **Move-out:** The landlord closes a tenancy with an end date. Open bill, prepaid, and deposit balances are shown separately for review. A deposit refund or explained deduction is recorded manually. The system does not decide whether money is legally owed.
11. **Listing eligibility:** A listing belongs to one unit and inherits that unit's owner. Only a vacant unit may have a published listing, and each unit has at most one active published listing. A flat owner can create a property with a single unit. A saved listing rent is an advertised price; an eventual tenancy stores its independently agreed rent.
12. **Listing states and discovery:** Draft, Published, Paused, Closed, or Hidden by admin. Only Published listings for still-vacant units appear in discovery. Images are optional; the academic demo may use fictional property photos or a neutral placeholder. The listing shows an area/address and owner display name, never private contact details by default.
13. **Inquiries and tenancy transition:** A signed-in tenant can start a thread for a listing, send messages, and see only their own threads. The owner sees only inquiries on their listings. Messages retain sender and timestamp and cannot be silently edited; either participant may close a thread. An inquiry does not reserve a unit or create a tenancy. When an owner creates an active tenancy for that unit, any published listing is closed in the same database transaction. Closing a tenancy merely makes the unit eligible for a new listing; it does not auto-publish an old one.
14. **Moderation:** An admin may hide a listing with a reason and later restore it to Paused for owner review. Hiding a listing leaves historic inquiries intact and does not cancel an existing tenancy. In P0, moderation is based on listing metadata and public content; private messages remain visible only to participants.

## 6. Main screens

| Landlord | Tenant | Admin |
| --- | --- | --- |
| Login; dashboard; properties and units; create/edit listing; my listings; listing inquiries and message thread; tenancy detail; monthly bill editor; payment review; advance ledger; maintenance board; reports. | Browse/search listings; listing detail; login/signup; my inquiries and message thread; dashboard; tenancy and bills; submit payment; confirmed receipts; advance balance; submit and track repairs. | Login; user accounts; account status; listing review and moderation; system overview. |

Each bill and tenancy detail page should display its current status and a dated activity history. The interface should work on a phone browser, but native apps are outside scope.

A signed-in tenant without an active tenancy sees a discovery and inquiry dashboard with a clear empty state for bills and repairs. Once an owner creates their tenancy, those management modules become available.

**Listing layout:** Cards show an actual unit image when available, area, rent, availability, and a clear view-details action; details show only relevant property photos and facts. Inquiry threads use a readable chronological message layout. Financial dashboards continue to prioritize figures over decorative images. Use the established BashaHishab navigation and design tokens in Stitch screens.

## 7. End-to-end demonstration flows

1. **Advertise and contact:** Owner registers a property with vacant unit A-3 at BDT 18,000 per month, saves a Draft listing, publishes it, and sees it in search. Prospective tenant Nadia Karim signs in and sends an inquiry; the owner replies in the private thread. An inquiry alone does not change occupancy.
2. **Begin tenancy:** Owner agrees with Nadia offline and creates a tenancy for A-3. The unit becomes occupied, the published listing closes, and another tenant cannot be assigned to A-3. For the accounting journey below, a separate unit A-2 has an active tenancy and separate prepaid rent and deposit entries.
3. **Bill:** Landlord generates this month's bill for A-2 with rent and an itemized electricity charge. Tenant sees the bill and due date.
4. **Pay:** Tenant submits a partial payment with a reference. The bill remains unpaid until landlord confirmation; then the outstanding amount decreases and a receipt appears.
5. **Prepaid rent:** Landlord applies a portion of available prepaid rent to the bill. The bill and prepaid ledger show matching entries; the deposit balance does not change.
6. **Repair:** Tenant reports a water leak. Landlord moves it to In Progress and then Resolved; tenant sees the timeline.
7. **Close:** Landlord views the monthly collection report, closes the A-2 tenancy, and reviews final outstanding, prepaid, and deposit balances. The unit returns to vacant and may be advertised again only after the owner publishes a new or reviewed listing.

## 8. Data model outline

| Entity | Key relationships and purpose |
| --- | --- |
| `users` | Account identity, password hash, role, status. |
| `properties` | Belongs to landlord user. |
| `units` | Belongs to property; contains unit label and default rent. |
| `tenancies` | Links tenant and unit; stores agreed rent, dates, billing day, status. |
| `bills` | Belongs to tenancy; unique tenancy plus billing month. |
| `bill_items` | Belongs to bill; charge type, description, quantity or amount. |
| `payment_submissions` | Belongs to tenancy; tenant claim, method, reference, status, reviewer, reviewed time. |
| `payment_allocations` | Links a confirmed submission to a bill and amount; supports partial payment. |
| `receipts` | One per confirmed submission, with unique receipt number. |
| `prepaid_ledger` | Belongs to tenancy; received, applied to a bill, or refunded, with dates and optional bill reference. |
| `deposit_ledger` | Belongs to tenancy; received, refunded, or explained move-out deduction, with date and note. |
| `maintenance_requests` | Belongs to tenancy; description, category, status, created date. |
| `maintenance_updates` | Belongs to request; actor, old and new status, note, timestamp. |
| `rental_listings` | Belongs to one unit and owner; title, description, advertised rent, availability, status, publication and moderation timestamps. Ensure at most one active published listing per unit in application transaction logic and database design. |
| `listing_images` | Belongs to a listing; validated image path, order, optional caption. Optional in P0, with a neutral placeholder if absent. |
| `listing_inquiries` | Links listing, prospective tenant, and owner; opened/closed state and timestamps. Historical links remain if a listing closes. |
| `inquiry_messages` | Belongs to an inquiry; sender, body, sent time, optional read time. |

**Database requirements:** Define primary and foreign keys, appropriate unique constraints and indexes, decimal monetary amounts, and explicit transaction boundaries for confirmation, prepaid application, and tenancy creation that closes a listing. Do not use floating-point types for currency. Index public discovery by status, area, and advertised rent; index inquiry threads by owner and tenant. Update the companion ER diagram and data dictionary with the four new entities before implementation. Preserve listings and conversations as history when units or accounts change status.

## 9. Acceptance criteria

| ID | Scenario | Expected result |
| --- | --- | --- |
| AC01 | Landlord attempts to assign a second active tenant to an occupied unit. | Request is rejected; existing tenancy remains unchanged. |
| AC02 | Landlord attempts to generate the same month's bill twice. | Duplicate is rejected; only one bill exists. |
| AC03 | Tenant submits payment but landlord has not confirmed it. | Submission is visible as pending; bill balance and receipts remain unchanged. |
| AC04 | Landlord confirms a partial payment. | Exactly one confirmation and receipt are recorded; only the confirmed amount reduces the balance. |
| AC05 | Landlord attempts to apply more prepaid rent than available or more than the bill requires. | Request is rejected; neither balance changes; deposit remains untouched. |
| AC06 | A tenant guesses another tenant's bill URL. | Access is denied and no private bill data is returned. |
| AC07 | A repair changes status twice. | Both dated updates remain visible in chronological order. |
| AC08 | A tenancy ends. | Historical bills remain readable; the unit can be assigned to a new tenancy. |
| AC09 | Dashboard totals are compared with individual records. | Collection and outstanding totals equal the relevant confirmed payments, allocations, and bills. |
| AC10 | Owner saves a draft listing for their vacant unit, then publishes it. | Draft is invisible in discovery; published listing appears with correct BDT rent, location, and availability. |
| AC11 | Owner tries to publish a listing for someone else's unit, for an occupied unit, or a second published listing for the same unit. | Request is rejected without changing either listing or occupancy. |
| AC12 | Visitor views a listing, then tries to send an inquiry. | Listing is readable; inquiry action requests tenant login. A signed-in tenant can send and read their own thread only. |
| AC13 | A tenant or owner guesses another inquiry URL. | Access is denied; private messages and contact details are not returned. |
| AC14 | Owner starts an active tenancy for an advertised unit. | Occupancy changes to occupied and its published listing closes atomically; historic messages remain readable to participants. |
| AC15 | Admin hides a published listing. | Listing disappears from browse/search; owner sees the reason; private inquiry history remains available to participants. |

## 10. Nonfunctional requirements and constraints

- **Cost:** No paid API or third-party service is needed; local development and a local demo are acceptable unless the instructor requires deployment.
- **Security:** Use ASP.NET Core password hashing and cookie authentication with the documented `users` table, parameterized EF Core queries or SQL commands, server-side validation, Razor output encoding, role and ownership checks, and antiforgery validation for forms that change data.
- **Privacy:** Use fictional contextual data for demonstrations. Do not require national ID numbers or store full payment account details.
- **Listing safety:** Validate image type and size on the server, store uploaded files outside executable code paths, escape descriptions and messages, and show only public listing fields to visitors. Rate-limit inquiry creation and message posting with simple server-side limits to reduce spam.
- **Reliability:** Database transactions protect operations that change more than one balance or record. Handle duplicate clicks and report errors without partial updates.
- **Usability:** Keep bill amounts, payment status, and advance balance visible in plain language. Support a narrow mobile browser layout.
- **Documentation:** Submit an ER diagram, schema SQL or migrations, sample data, use-case flows, setup instructions, and a brief explanation of key SQL reports.

## 11. Validation plan

The course outline asks students to collect requirements from real people or organizations. Interview at least five tenants and two small landlords, ideally including a student renter and an owner managing a few units. Ask to see an anonymized example of a rent bill or ledger only with permission. Test the prototype with two people from each role if possible.

**Questions to validate:** Where do tenants currently find vacant units, and which listing details or photos do they trust? Do owners want prospective tenants to message inside the site? How are rent and utilities calculated? Is advance money used as a future rent credit, a refundable deposit, or both? Who issues and keeps receipts? What happens after a partial payment? How are repairs reported and marked resolved? Which data would either party refuse to store online?

**Decision gate:** If participants do not want a shared landlord and tenant system, narrow the prototype to landlord-managed billing with tenant read-only access. Keep the same database learning goals.

## 12. Risks and open decisions

| Item | Proposed handling |
| --- | --- |
| Course stack approval | Confirm that C#, ASP.NET Core, and SQL Server satisfy the instructor's database programming requirements before implementation. |
| Scope for two students | Implement a compact listing and inquiry vertical slice, then billing and payment integrity. Keep saved searches, notifications, appointment scheduling, and rich moderation in P1 or later. |
| Listing trust and spam | Listings are owner submitted, not verified ownership claims. Use an admin hide action, basic input and upload validation, and simple posting limits; do not promise verified availability. |
| Advance terminology | Interviews must distinguish refundable deposit from rent paid in advance. Two separate ledgers and balances are specified in the companion database design. |
| Disputed payment | Show a submitted claim and landlord decision with a note. The system cannot verify an external transfer. |
| Real deployment | Decide with the instructor whether local demo is sufficient; avoid putting real financial or identity data in an unreviewed deployment. |

## 13. Suggested build sequence

1. Interview users and confirm the professor accepts the C# and SQL Server stack and deliverable requirements.
2. Extend the companion ER diagram, data dictionary, and flows for listings, inquiries, and listing-to-tenancy transition; validate the advance distinction with interviewees.
3. Build login and ownership checks, then properties, units, and rental listings with discovery.
4. Build private inquiry threads and tenancy creation that closes a published listing.
5. Build bill creation, payment submission, confirmation, receipt, and advance transactions.
6. Add maintenance, basic listing moderation, and reports; seed realistic fictional example data.
7. Run the acceptance scenarios, fix balance and access errors, and prepare the presentation.

---

**PRD boundary:** This document describes the proposed course product. User interviews and instructor feedback should be recorded as revisions before coding begins.
