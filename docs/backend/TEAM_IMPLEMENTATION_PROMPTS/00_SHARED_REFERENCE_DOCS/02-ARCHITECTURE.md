# 02 — Architecture & Code Organization

## Chosen delivery architecture
**Modular monolith**, one deployable `TaskFlow.Api` project and a single `TaskFlowDbContext` for the short MVP schedule. Features live in `Modules/<Feature>/{Controllers,DTOs,Services,Entities,Validators}` with entity configurations in `Data/Configurations`. This is a pragmatic single-project design, not a claim of multi-project Clean Architecture.

```text
HTTP Client (Vanilla JS fetch)
  -> ASP.NET Core Routing
  -> Exception handling / Authentication / Authorization
  -> Feature Controller (HTTP, binding, status codes)
  -> Feature Service (use case, access checks, transactions)
  -> EF Core DbContext -> SQL Server
  -> Infrastructure adapters (mail, storage, current user)
```

## Ownership
- `Common/`: contracts, response types, auth policies, middleware, interfaces; Mostafa owns architectural consistency.
- `Data/`: single DbContext, EF configurations, migrations, demo seeding. Each feature owner supplies its configurations; migration merges controlled centrally.
- `Infrastructure/`: email/file storage/identity implementations, config.
- `Modules/`: self-contained business use cases. Never create per-developer DBs or parallel auth stores.

## Rules
1. Never use domain entities as publicly writable request models; use separate request/response DTOs.
2. Controllers remain thin. Services check ownership, membership, and business invariants; never trust `role` from request body.
3. Return 401 for unauthenticated; 403 for forbidden, 404 when hiding inaccessible resource existence; distinguish appropriately.
4. Use async EF APIs and cancellation token. Project/Workspace queries always tenant-scoped.
5. Inject services via DI **before** `builder.Build()`; avoid new DbContexts or static ambient connections.
6. Avoid repository abstraction for its own sake; direct DbContext inside feature service is acceptable for this timeboxed project.
7. Use transactions for multi-record member invitations, transitions, reviews, and other atomic workflows; add optimistic concurrency where collisions matter.
8. No mutable shared global current workspace; current workspace must be request-scoped and authorized.
9. Make timestamps UTC; client selects display timezone (Africa/Cairo default in UI) without changing persisted instants.
10. For large lists, SQL-side filtering/order/pagination (not in-memory pagination).

## Implementation workflow
Feature PR includes entity/config, DTOs, validators, service, controller, tests, frontend API contract update, docs update, and a migration if needed. Proposed naming should be unified against existing scaffold paths rather than duplicated.
