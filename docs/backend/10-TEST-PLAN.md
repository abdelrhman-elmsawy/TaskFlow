# 10 — Test Plan and Quality Gates

## Layers
1. Unit: business validations and permission matrix without DB.
2. Integration: API + test SQL Server/LocalDB with disposable data, migrations, authenticated requests and status codes.
3. End-to-end browser: actual Vanilla JS pages call API and render UI states.
4. Security negative tests: cross-workspace IDOR, cross-client leaks, role escalation, token expiry/replay, unauthenticated mutations.

## Critical test cases
| Test | Expected |
|---|---|
| Register duplicate/weak password | validation/conflict, no duplicate account |
| Login unverified/wrong password | denied, no enumeration |
| Create Workspace | owner membership created transactionally |
| Add same member twice | conflict, unique index |
| Last owner removal | denied |
| Project wrong workspace | forbidden or hidden |
| Create and assign task | valid scoped member only |
| Move task across board | new position persisted atomically, no foreign-project column |
| One user starts two timers | only one active timer |
| Time entry end < start | validation error |
| Report project outside membership | denied |
| Client reads unpublished version | denied |
| Client reviews version twice | idempotent or conflict per contract |
| Revoke client grant | subsequent portal/download request denied |
| Upload executable/oversized file | rejected |
| LocalDB migration from clean DB | creates schema without manual tables |

## Minimum done per PR
Build passing; migration reviewed; at least happy-path + invalid-input + unauthorized tests; OpenAPI updated; frontend verifies loading/empty/error and successful persistence; reviewer approves. No test should require production credentials.

## Demo smoke sequence
Register -> verify -> login -> create workspace -> invite member -> create project -> create/move/complete task -> time entry -> dashboard report -> create client -> grant project -> publish deliverable -> approve/request changes; reload pages and confirm saved data.
