# BashaHishab: ER Diagram, Data Dictionary, and Main Flows

**Version:** 1.0, stack revision 1 October 2026  
**Date:** 1 October 2026  
**Companion to:** BashaHishab PRD v1.0  
**Implementation target:** C# + ASP.NET Core MVC + Entity Framework Core + SQL Server, local academic prototype  
**Payment handling:** Manual records only; no payment gateway, payment API, or automatic transfer verification. A gateway is a possible future expansion.  
**Data policy:** All examples below are fictional contextual demo data. Do not use real personal or financial identifiers in the presentation.

**Schema conventions:** Use SQL Server `BIGINT IDENTITY(1,1)` for generated primary keys, `NVARCHAR` for user-entered text, `DATETIME2` for timestamps, `BIT` for true/false values, and `DECIMAL(12,2)` for BDT amounts. Replace MySQL-style enums with `NVARCHAR` columns and SQL Server `CHECK` constraints. EF Core migrations should create the schema; include SQL scripts or explained queries for the course's database requirements. The rental listing and inquiry entities added to the PRD still need a separate ER and data dictionary extension.

## 1. Design decisions

The database stores **charges**, **claimed payments**, **confirmed payments**, **prepaid rent**, and **refundable security deposits** as distinct concepts. A tenant may type in a bKash, Nagad, bank, or cash payment reference, but that is only a *claim* until the landlord checks it outside the application and confirms it. The prototype does not connect to those services.

| Term | Meaning in this system | Effect on a monthly bill |
| --- | --- | --- |
| Monthly charge | Rent or a line item such as electricity and service charge. | Increases the amount due. |
| Submitted payment | Tenant's report of money handed over or sent. | None while pending or rejected. |
| Confirmed payment | Landlord's recorded confirmation of an external cash or transfer payment. | Reduces the amount due by its allocated amount. |
| **Prepaid rent** | Money explicitly intended to cover future rent or bills. | Reduces a bill **only after** a separate allocation entry is posted. |
| **Security deposit** | Refundable amount held against possible obligations at move-out, subject to the parties' agreement. | **Never automatically** reduces an ordinary monthly bill. Any move-out deduction requires a separate explained entry. |

**Language to validate in interviews:** People may call both a deposit and prepaid rent “advance.” The registration form must ask which one they mean and record the two amounts separately. The application does not decide legal rights or whether a deduction is justified.

## 2. ER diagram

The diagram is split into two views for readability. `tenancies.id` is the shared link between them. Cardinality means one record on the left can have many records on the right unless otherwise noted.

### 2.1 Rental, billing, and payments

```mermaid
erDiagram
    USERS ||--o{ PROPERTIES : owns
    USERS ||--o{ TENANCIES : rents
    PROPERTIES ||--o{ UNITS : contains
    UNITS ||--o{ TENANCIES : has_history
    TENANCIES ||--o{ BILLS : billed_for
    BILLS ||--|{ BILL_ITEMS : contains
    TENANCIES ||--o{ PAYMENT_SUBMISSIONS : submits
    PAYMENT_SUBMISSIONS ||--o{ PAYMENT_ALLOCATIONS : allocated_to
    BILLS ||--o{ PAYMENT_ALLOCATIONS : receives
    PAYMENT_SUBMISSIONS ||--o| RECEIPTS : confirms_as
    TENANCIES ||--o{ PREPAID_LEDGER : records
    BILLS ||--o{ PREPAID_LEDGER : credit_applied_to
    TENANCIES ||--o{ DEPOSIT_LEDGER : records

    USERS {
      bigint id PK
      varchar full_name
      varchar email UK
      varchar password_hash
      enum role
    }
    PROPERTIES {
      bigint id PK
      bigint landlord_id FK
      varchar name
      varchar address
    }
    UNITS {
      bigint id PK
      bigint property_id FK
      varchar unit_label
      decimal default_rent
    }
    TENANCIES {
      bigint id PK
      bigint unit_id FK
      bigint tenant_id FK
      decimal agreed_rent
      enum status
    }
    BILLS {
      bigint id PK
      bigint tenancy_id FK
      date billing_month
      date due_date
    }
    BILL_ITEMS {
      bigint id PK
      bigint bill_id FK
      enum charge_type
      decimal amount
    }
    PAYMENT_SUBMISSIONS {
      bigint id PK
      bigint tenancy_id FK
      bigint submitted_by FK
      decimal amount
      enum status
    }
    PAYMENT_ALLOCATIONS {
      bigint id PK
      bigint payment_id FK
      bigint bill_id FK
      decimal amount
    }
    RECEIPTS {
      bigint id PK
      bigint payment_id FK,UK
      varchar receipt_number UK
    }
    PREPAID_LEDGER {
      bigint id PK
      bigint tenancy_id FK
      bigint bill_id FK
      enum entry_type
      decimal amount
    }
    DEPOSIT_LEDGER {
      bigint id PK
      bigint tenancy_id FK
      enum entry_type
      decimal amount
    }
```

### 2.2 Maintenance history

```mermaid
erDiagram
    TENANCIES ||--o{ MAINTENANCE_REQUESTS : reports_during
    USERS ||--o{ MAINTENANCE_REQUESTS : opened_by
    MAINTENANCE_REQUESTS ||--o{ MAINTENANCE_UPDATES : has
    USERS ||--o{ MAINTENANCE_UPDATES : recorded_by

    TENANCIES {
      bigint id PK
      bigint unit_id FK
      bigint tenant_id FK
    }
    USERS {
      bigint id PK
      enum role
    }
    MAINTENANCE_REQUESTS {
      bigint id PK
      bigint tenancy_id FK
      bigint opened_by FK
      enum status
    }
    MAINTENANCE_UPDATES {
      bigint id PK
      bigint request_id FK
      bigint actor_id FK
      enum to_status
    }
```

**Diagram notes:** The `USERS` to `TENANCIES` line refers to the tenant role through `tenant_id`; the landlord reaches a tenancy through property and unit. `BILLS` to `PREPAID_LEDGER` is optional because an entry recording money received has no bill. One confirmed payment can be allocated across bills, though the initial UI may restrict it to one bill. A receipt is absent until confirmation.

## 3. Data dictionary

### 3.1 Identity and rental structure

| Table | Column | SQL Server type | Null? | Key / rule | Description |
| --- | --- | --- | --- | --- | --- |
| `users` | `id` | BIGINT | No | PK, IDENTITY(1,1) | User identifier. |
| | `full_name` | NVARCHAR(120) | No | | Fictional name in demo. |
| | `email` | NVARCHAR(190) | No | Unique | Login identifier. |
| | `password_hash` | NVARCHAR(255) | No | | ASP.NET Core password hasher output. |
| | `role` | NVARCHAR(24) | No | CHECK (role IN ('admin','landlord','tenant')); | Prototype account role. |
| | `is_active` | BIT | No | Default 1 | Blocks disabled account login. |
| | `created_at` | DATETIME2 | No | | Account creation time. |
| `properties` | `id` | BIGINT | No | PK | Property identifier. |
| | `landlord_id` | BIGINT | No | FK to `users.id` | Must reference a landlord account; verify in application. |
| | `name` | NVARCHAR(120) | No | | Property display name. |
| | `address` | NVARCHAR(255) | No | | Demo address. |
| | `created_at` | DATETIME2 | No | | Creation time. |
| `units` | `id` | BIGINT | No | PK | Unit identifier. |
| | `property_id` | BIGINT | No | FK to `properties.id` | Parent property. |
| | `unit_label` | NVARCHAR(30) | No | Unique with `property_id` | Example: `A-2`. |
| | `default_rent` | DECIMAL(12,2) | No | At least zero | Suggested amount for a future tenancy; never changes old bills. |
| | `created_at` | DATETIME2 | No | | Creation time. |
| `tenancies` | `id` | BIGINT | No | PK | Rental relationship identifier. |
| | `unit_id` | BIGINT | No | FK to `units.id` | Rented unit. |
| | `tenant_id` | BIGINT | No | FK to `users.id` | Must reference tenant account. |
| | `start_date` | DATE | No | | Agreed start. |
| | `end_date` | DATE | Yes | At least `start_date` | Filled when closed. |
| | `agreed_rent` | DECIMAL(12,2) | No | Greater than zero | Frozen tenancy rate, independent of unit default. |
| | `billing_day` | TINYINT | No | 1 through 28 | Avoids missing dates in short months. |
| | `status` | NVARCHAR(24) | No | CHECK (status IN ('active','closed')); | One active tenancy per unit. |
| | `created_at` | DATETIME2 | No | | Creation time. |

**Occupancy is derived** from the presence of an active tenancy. Do not maintain a separate editable `units.occupied` flag that can drift out of sync. In SQL Server, enforce one active tenancy per unit with a unique filtered index, for example `CREATE UNIQUE INDEX UX_tenancies_active_unit ON tenancies(unit_id) WHERE status = 'active';`. Create the tenancy and close any published listing in one transaction; handle a uniqueness conflict without leaving a partial record.

### 3.2 Bills, payment claims, and receipts

| Table | Column | SQL Server type | Null? | Key / rule | Description |
| --- | --- | --- | --- | --- | --- |
| `bills` | `id` | BIGINT | No | PK | Bill identifier. |
| | `tenancy_id` | BIGINT | No | FK to `tenancies.id`; unique with `billing_month` | One bill per tenancy and month. |
| | `billing_month` | DATE | No | First day of month | Example: `2026-10-01`. |
| | `due_date` | DATE | No | | Payment due date. |
| | `created_at` | DATETIME2 | No | | Posting time. |
| `bill_items` | `id` | BIGINT | No | PK | Charge line identifier. |
| | `bill_id` | BIGINT | No | FK to `bills.id` | Parent bill. |
| | `charge_type` | NVARCHAR(24) | No | CHECK (charge_type IN ('rent','electricity','water','service','other')); | Charge category. |
| | `description` | NVARCHAR(160) | No | | Human-readable label. |
| | `amount` | DECIMAL(12,2) | No | Greater than or equal to zero | Charged amount in BDT. |
| `payment_submissions` | `id` | BIGINT | No | PK | Claimed external payment. |
| | `tenancy_id` | BIGINT | No | FK to `tenancies.id` | Payment context. |
| | `submitted_by` | BIGINT | No | FK to `users.id` | Tenant who submitted, or landlord recording cash with attribution. |
| | `amount` | DECIMAL(12,2) | No | Greater than zero | Claimed amount. |
| | `payment_date` | DATE | No | | Date reported by payer. |
| | `method` | NVARCHAR(24) | No | CHECK (method IN ('cash','bank','bkash','nagad','other')); | Manual description only; no integration. |
| | `reference_note` | NVARCHAR(120) | Yes | | Optional fictional transaction note, never a credential. |
| | `status` | NVARCHAR(24) | No | CHECK (status IN ('submitted','confirmed','rejected')); Default `submitted` | Review state. |
| | `reviewed_by` | BIGINT | Yes | FK to `users.id` | Confirming or rejecting landlord. |
| | `reviewed_at` | DATETIME2 | Yes | | Review timestamp. |
| | `rejection_reason` | NVARCHAR(255) | Yes | Required if rejected | Explanation to tenant. |
| | `created_at` | DATETIME2 | No | | Submission timestamp. |
| `payment_allocations` | `id` | BIGINT | No | PK | Allocation identifier. |
| | `payment_id` | BIGINT | No | FK to `payment_submissions.id`; unique with `bill_id` | Only confirmed payments may have allocations. |
| | `bill_id` | BIGINT | No | FK to `bills.id` | Bill receiving money. |
| | `amount` | DECIMAL(12,2) | No | Greater than zero | Allocated confirmed amount. |
| `receipts` | `id` | BIGINT | No | PK | Receipt identifier. |
| | `payment_id` | BIGINT | No | FK to `payment_submissions.id`, unique | Exactly one receipt per confirmed submission. |
| | `receipt_number` | NVARCHAR(32) | No | Unique | Human-readable number. |
| | `issued_at` | DATETIME2 | No | | Confirmation time. |

**Balance formula:** `bill_total = SUM(bill_items.amount)`; `paid = SUM(payment_allocations.amount for confirmed payments)`; `prepaid_applied = SUM(prepaid_ledger.amount where type='applied' and bill_id=this bill)`; `outstanding = bill_total - paid - prepaid_applied`. Require `outstanding >= 0`. Do not store a separately editable total or outstanding balance. In the first UI, apply a payment only to its selected bill and require the allocation to equal the confirmed amount; the schema permits more flexible allocation in a future version.

### 3.3 Two separate advance ledgers

| Table | Column | SQL Server type | Null? | Key / rule | Description |
| --- | --- | --- | --- | --- | --- |
| `prepaid_ledger` | `id` | BIGINT | No | PK | Prepaid entry. |
| | `tenancy_id` | BIGINT | No | FK to `tenancies.id` | Whose prepaid rent it is. |
| | `bill_id` | BIGINT | Yes | FK to `bills.id` | Required only for `applied`; bill must share tenancy. |
| | `entry_type` | NVARCHAR(24) | No | CHECK (entry_type IN ('received','applied','refunded')); | Receipt of funds, application to a bill, or cash refund. |
| | `amount` | DECIMAL(12,2) | No | Greater than zero | BDT amount. |
| | `recorded_by` | BIGINT | No | FK to `users.id` | Landlord making the manual entry. |
| | `note` | NVARCHAR(255) | Yes | | Explanation or reference. |
| | `recorded_at` | DATETIME2 | No | | Entry time. |
| `deposit_ledger` | `id` | BIGINT | No | PK | Deposit entry. |
| | `tenancy_id` | BIGINT | No | FK to `tenancies.id` | Whose deposit it is. |
| | `entry_type` | NVARCHAR(24) | No | CHECK (entry_type IN ('received','refunded','deducted')); | Manual deposit receipt, refund, or explained move-out deduction. |
| | `amount` | DECIMAL(12,2) | No | Greater than zero | BDT amount. |
| | `recorded_by` | BIGINT | No | FK to `users.id` | Landlord making the manual entry. |
| | `note` | NVARCHAR(255) | Yes | Required for `deducted` | Reason for deduction; not a legal ruling. |
| | `recorded_at` | DATETIME2 | No | | Entry time. |

**Prepaid balance:** received minus applied minus refunded. **Deposit balance:** received minus refunded minus deducted. Neither balance may go below zero. In P0, `deposit_ledger.deducted` is available **only during move-out settlement** and does not pay a monthly bill. To apply a deposit toward an unpaid bill in a later version, create an explicit paired settlement and bill allocation, with both sides posted in one transaction. Never quietly reclassify a deposit as prepaid rent.

For both ledgers, a `received` or `refunded` row records a landlord-confirmed **manual** external exchange. The tenant can see the entry; the application has not verified the money through a gateway. No payment reference is needed for the demo.

### 3.4 Maintenance

| Table | Column | SQL Server type | Null? | Key / rule | Description |
| --- | --- | --- | --- | --- | --- |
| `maintenance_requests` | `id` | BIGINT | No | PK | Repair request. |
| | `tenancy_id` | BIGINT | No | FK to `tenancies.id` | Unit and tenancy context. |
| | `opened_by` | BIGINT | No | FK to `users.id` | Tenant reporter. |
| | `category` | NVARCHAR(24) | No | CHECK (category IN ('plumbing','electricity','structure','other')); | Request category. |
| | `description` | NVARCHAR(MAX) | No | | Problem description. |
| | `status` | NVARCHAR(24) | No | CHECK (status IN ('open','in_progress','resolved')); Default `open` | Current status. |
| | `created_at` | DATETIME2 | No | | Opened timestamp. |
| `maintenance_updates` | `id` | BIGINT | No | PK | History entry. |
| | `request_id` | BIGINT | No | FK to `maintenance_requests.id` | Parent request. |
| | `actor_id` | BIGINT | No | FK to `users.id` | Person changing status. |
| | `from_status` | NVARCHAR(20) | Yes | | Prior status; null for opening record if used. |
| | `to_status` | NVARCHAR(20) | No | | New status. |
| | `note` | NVARCHAR(255) | Yes | | Work update. |
| | `created_at` | DATETIME2 | No | | Update timestamp. |

### 3.5 Shared integrity and access rules

- Index every foreign key. Add unique indexes on `users.email`, `(units.property_id, units.unit_label)`, `(bills.tenancy_id, bills.billing_month)`, `receipts.payment_id`, and `receipts.receipt_number`.
- Use `DECIMAL(12,2)` for money. Do not use floats for currency or store BDT amounts as formatted strings.
- Keep all financial history when an account or property is deactivated; do not cascade-delete billing records.
- Check linked ownership and tenancy in ASP.NET Core services/controllers before every read or write. A landlord may review payments only for a tenancy in their own property; a tenant may read only their own tenancies.
- Check cross-table rules in EF Core database transactions because foreign keys alone cannot enforce role, same-tenancy bill allocations, or nonnegative running ledger balances.
- On payment confirmation, lock the payment and target bill, check pending state and remaining balance, insert allocation and receipt, then update status and commit. Roll back all changes on failure.
- On prepaid application, lock relevant tenancy or ledger balance and bill, check both balances, insert a ledger entry, and commit. Recheck on duplicate clicks.
- Include a server-side ownership check, EF Core parameterization for routine queries, antiforgery validation, ASP.NET Core password hashing and cookie authentication, and Razor HTML output encoding. Explicit raw SQL must also use parameters.

## 4. Three main product flows

### Flow 1: Property and tenancy setup

```mermaid
flowchart TD
    A["Landlord logs in"] --> B["Creates property and unit"]
    B --> C["Selects tenant and enters rental terms"]
    C --> D{"Unit has an active tenancy?"}
    D -- Yes --> E["Reject duplicate tenancy"]
    D -- No --> F["Create tenancy"]
    F --> G["Record prepaid rent and deposit separately"]
    G --> H["Tenant sees tenancy details"]
```

**Inputs:** Property name and address, unit label, tenant account, start date, agreed rent, billing day, and two separately labeled optional amounts: prepaid rent and refundable deposit.  
**Stored records:** `properties`, `units`, `tenancies`, and, if amounts were manually received, `prepaid_ledger` and `deposit_ledger`.  
**Checks:** Landlord owns property; unit is not already active; tenant has tenant role; both balances start from their own ledger entries. Do not claim money was received unless landlord records that external receipt.  
**Output:** Active tenancy; unit displays as occupied; tenant can view details.

### Flow 2: Bill, manual payment confirmation, and prepaid credit

```mermaid
flowchart TD
    A["Landlord posts monthly bill"] --> B["Tenant sees itemized charges"]
    B --> C["Tenant submits manual payment details"]
    C --> D{"Landlord confirms?"}
    D -- No --> E["Reject with reason; bill unchanged"]
    D -- Yes --> F["Allocate payment and issue receipt"]
    F --> G{"Apply prepaid rent?"}
    G -- Yes --> H["Check credit and reduce bill balance"]
    G -- No --> I["Show current outstanding"]
    H --> I
```

**Inputs:** Billing month, rent and utility amounts, due date, tenant-submitted cash or transfer method, amount and optional reference, landlord decision, and optional prepaid amount.  
**Stored records:** `bills`, `bill_items`, `payment_submissions`, `payment_allocations`, `receipts`, and optionally `prepaid_ledger`.  
**Checks:** Unique month per tenancy; positive amounts; submitted payment has no financial effect; confirmation cannot be repeated; allocations plus prepaid credit cannot exceed bill total; available prepaid credit cannot become negative. The landlord checks a transfer outside the system.  
**Output:** A readable itemized bill, confirmation status, receipt for confirmed payment, and correct outstanding and prepaid balances. The refundable security deposit remains unchanged.

### Flow 3: Repair request and resolution

```mermaid
flowchart TD
    A["Tenant reports a problem"] --> B["System creates Open request"]
    B --> C["Landlord reviews and adds update"]
    C --> D["Status changes to In Progress"]
    D --> E["Landlord marks Resolved with note"]
    E --> F["Both see dated history"]
```

**Inputs:** Category, description, landlord updates and resolution note.  
**Stored records:** `maintenance_requests` and `maintenance_updates`.  
**Checks:** Request belongs to tenant's tenancy; only its property's landlord changes status; every change inserts an update.  
**Output:** Both parties see current status and a chronological history.

**Move-out is a supporting workflow:** Landlord records an end date, reviews unpaid bills, prepaid balance, and deposit balance, manually records any refund or explained deposit deduction, and closes the tenancy. These balances remain visible as history. No automated deduction or transfer occurs.

## 5. Fictional demo dataset and expected calculations

All names, addresses, and references below are invented. Amounts are illustrative, not a statement about market prices or local law.

| Record | Demo value |
| --- | --- |
| Landlord | Farhana Rahman, `farhana.demo@example.test` |
| Tenant | Imran Kabir, `imran.demo@example.test` |
| Property | Green Lane House, fictional Mirpur address |
| Units | A-2 occupied by Imran; A-3 vacant |
| Tenancy | A-2 starts 1 October 2026; agreed rent BDT 15,000; billing day 5 |
| Prepaid rent | BDT 3,000 recorded as received |
| Refundable security deposit | BDT 15,000 recorded separately as received |
| October bill | Rent 15,000 + electricity 1,200 + service charge 1,000 = **BDT 17,200** |
| Submitted payment | BDT 10,000, manual bKash reference `DEMO-ONLY-001`; initially pending |
| After confirmation | BDT 10,000 allocated; receipt created; bill outstanding **BDT 7,200** |
| Prepaid allocation | BDT 2,000 applied to October bill; bill outstanding **BDT 5,200**; prepaid balance **BDT 1,000** |
| Deposit after October billing | Still **BDT 15,000**; ordinary billing did not consume it |
| Repair request | Water tap leak: Open → In Progress → Resolved with dated notes |

**Demo assertions:** Before landlord confirmation, the bill remains BDT 17,200 outstanding and no receipt exists. After confirmation and prepaid application, the bill is BDT 5,200 outstanding. If the tenant then submits BDT 5,200 and the landlord confirms it, the bill is Paid; prepaid remains BDT 1,000 and deposit remains BDT 15,000.

## 6. Query and demonstration checklist

1. Show an ER diagram and foreign keys; explain why `tenancies` links a user to a unit over time.
2. Query occupied versus vacant units using active tenancies.
3. Join bills to bill items, confirmed payment allocations, and applied prepaid entries to calculate outstanding amounts without double counting. Aggregate each child table first, then join the aggregates.
4. Group confirmed collections by month for one landlord; exclude pending and rejected claims.
5. List overdue bills with positive outstanding amounts and due dates before today.
6. Query the separate prepaid and deposit ledgers to demonstrate why the two balances cannot be merged.
7. Attempt duplicate monthly billing, double confirmation, overdrawing prepaid credit, and accessing another tenant's bill. Show rejection and intact data.

## 7. Future expansion, explicitly excluded now

An optional later release could integrate a payment provider. That would need provider approval and documentation, secure callbacks, reconciliation, refunds, error handling, and a design for distinguishing provider-confirmed events from manually confirmed entries. The current schema and UI must not imply it already verifies payments.

## 8. Open questions for the team and instructor

1. Are C#, ASP.NET Core, and SQL Server accepted for this course, and is a local web demo sufficient?
2. Should the course prototype implement move-out deposit deductions or only show the balances and leave deductions as an explained future workflow?
3. For the intended interviewees, does “advance” mean prepaid rent, refundable security deposit, or both?
4. Can the team interview at least one small landlord and several renters to confirm bill and repair practices?

**Recommended next step:** Draw the three key screens on paper, then implement the schema and seeded demo data before building dashboard charts.
