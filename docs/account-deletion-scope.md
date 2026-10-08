# Self-service account deletion — new scope

This scope was requested after the original P0 baseline. It does not authorize deleting current database records during frontend work.

## Confirmed requirements

- The user submits their own deletion request for Admin review; deletion is not immediate.
- Active tenancies, outstanding balances, pending claims and owned active listings block request submission until resolved.
- Required financial and lifecycle history is preserved.
- Existing Admin enable/disable is separate from account deletion.

## Proposed technical mapping — requires schema review before migration

The current schema has no deletion-request entity. Add a dedicated account deletion request record referencing the existing Identity user, with request timestamp, request state, reviewer identity, review timestamp and review outcome/reason. Candidate states are Pending Review, Approved and Rejected. Prevent concurrent duplicate pending requests for the same account. Preserve review history and enforce authenticated ownership and explicit Admin authorization on the server.

Validate dependencies at submission and again before approval, with an atomic command and state/concurrency protection. The existing protected-command antiforgery and Identity security rules still apply. A GET or navigation action must never delete or disable an account. Do not cascade-delete financial records, receipts, tenancies or history. Identity records are not deleted through generic CRUD.

## Genuine product decisions still needed

1. The effect of approved deletion: account closure with retained identity, anonymization of permitted profile fields, or another explicitly defined retention policy. This must define which personal identifiers remain and whether email/phone can later be reused.
2. How the policy applies to Admin accounts, including the sole remaining enabled Admin.
3. Whether paused/hidden listings count as active deletion blockers and whether Scheduled/Pending tenancies also block requests. The confirmed dependency categories are retained; their treatment must not be silently expanded or narrowed.

Until these decisions and the schema addition are reviewed, account settings describe the confirmed policy and clearly state that request submission is not available. No deletion endpoint, request persistence, migration or destructive operation is implemented.
