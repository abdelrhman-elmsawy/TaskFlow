# 02 — Architecture & Code Organization

## Chosen delivery architecture
A modular monolith: one deployable `TaskFlow.Api` project and one `TaskFlowDbContext` for the MVP. Features live under `Modules/<Feature>/{Controllers,DTOs,Services,Entities,Validators}` with EF configurations under `Data/Configurations`.

```text
Vanilla JS fetch
  -> ASP.NET Core routing
  -> exception handling / authentication / authorization
  -> feature controller
  -> feature service (use case + access checks + transactions)
  -> single EF Core DbContext -> SQL Server
  -> infrastructure adapters (email, storage, current user)
```

## Ownership
- `Common/`: shared contracts, response types, auth policies, middleware, interfaces. Mostafa owns architectural consistency.
- `Data/`: single DbContext, EF configurations, migrations, seeding. Feature owners provide configurations; migrations are coordinated centrally.
- `Infrastructure/`: email, file storage, identity implementations and configuration.
- `Modules/`: business use cases. Never create per-developer databases or parallel authentication stores.

## Rules
1. Do not expose EF entities as writable request models; use separate DTOs.
2. Keep controllers thin. Services enforce ownership, membership, and invariants; never trust roles from request bodies.
3. Return 401 for unauthenticated, 403 for forbidden, and 404 when resource existence should be hidden.
4. Use async EF APIs and CancellationToken. Scope all project/workspace queries by authorized tenant membership.
5. Register dependencies before `builder.Build()`; avoid new DbContexts and static ambient connections.
6. Direct DbContext use in feature services is acceptable; avoid unnecessary repository abstraction.
7. Use transactions for multi-record invitations, transitions, reviews, and atomic workflows. Add optimistic concurrency where needed.
8. Do not use mutable global current-workspace state; current workspace is request-scoped and authorized.
9. Store timestamps in UTC; UI can display in a chosen timezone (Africa/Cairo is the current UI default).
10. Filter/order/page in SQL before materialization.

## Repository bootstrap note
The target GitHub repository was empty at bootstrap. The source archive referenced by the documentation is not present in this repository yet. Port the authoritative project foundation and verify it before coding modules; these documents alone cannot establish namespaces, shared API types, package versions, or actual project paths.
