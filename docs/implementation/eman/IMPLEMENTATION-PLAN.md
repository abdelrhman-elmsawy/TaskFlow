# Eman Backend Implementation Plan

**Repository:** `abdelrhman-elmsawy/TaskFlow`  
**Target branch:** `main`  
**Scope:** Clients, Deliverables, Client Portal  
**Status:** Partial implementation on `main` — Clients, Contacts and client Activity are implemented with automated tests. The repository contains architecture/scope documents for Mostafa's Identity, Ahmed's Workspaces/Projects, and Eman's remaining modules, but the corresponding executable backend modules and runtime integrations are not present yet.

## Current repository and implementation finding
The repository now contains the ASP.NET Core API, EF Core/SQL Server foundation, tests and frontend adapters. Eman's implemented source currently covers client CRUD, contacts and paginated client activity. These paths have controller/service/model tests and recent GitHub Actions runs on `main` are green.

The implementation is intentionally incomplete beyond that slice. The current source tree does not yet contain Eman Deliverables or Client Portal modules, nor a real invitation/Identity mapping flow or explicit client-project grants. A repository-wide source-tree check also found no Workspace/WorkspaceMember/Project/ProjectMember backend entities, invitation services, email/storage adapters, or EF migration files; those concepts are described in backend specification documents only. Do not describe those capabilities as implemented, and do not create mock endpoints or substitute identity/storage/email behavior.

The existing workspace guard in the current client/activity paths compares the authenticated user's workspace claim to the route workspace. This is not a substitute for authoritative workspace membership or project-level authorization. Keep that limitation visible until Ahmed's membership/permission contracts are integrated.

## Required foundation handoff
Before implementing dependent features, verify and integrate the shared runtime implementations. The repository has written architecture and execution specifications, but proposed endpoints and ownership notes in those documents are not themselves executable contracts. Verify, at minimum:
- `TaskFlow.Api` project and target framework (`net10.0`).
- `Program.cs`, middleware order, DI registrations, authentication/session strategy.
- `Data/TaskFlowDbContext.cs`, `ApplicationUser : IdentityUser<Guid>`, Identity configuration, and current migrations.
- Shared `ApiResponse<T>`, `ApiError`, `PagedResult<T>`, `Permissions`, `PermissionService`, `ICurrentUserService`, `IEmailService`, and `IFileStorageService`.
- Existing Workspace/WorkspaceMember/Project/ProjectMember entity namespaces, keys, and permission APIs.
- Relevant frontend HTML/CSS/Vanilla JS and current mock/API calls.

Do not replace shared foundation files or create another DbContext/Identity store. Any migration must be coordinated with the project lead and validated against the shared SQL Server schema.

## Workspace and Project data foundation (2026-12-11)\n\nThe first shared-domain implementation is now present on `main`: `Workspace`, `WorkspaceMember`, `Project`, and `ProjectMember`, with SQL Server EF configurations, unique membership constraints, role/status check constraints, restrictive owner/project relationships, model metadata tests, workspace create/list endpoints, and project create/list endpoints. Workspace creation persists the owner membership in the same `SaveChanges`; project creation is restricted to workspace Owner/Admin and adds the creator as a project member. Workspace member listing is membership-scoped; role changes are limited to Owner/Admin, only Owner may assign Admin, and the Owner row cannot be demoted or removed without a dedicated transfer flow. Removing a member revokes their project memberships in the same `SaveChanges`. Project-member management is limited to workspace Owner/Admin, and target users must already be workspace members; reads require workspace membership plus project membership for non-admin users. Project update/archive/restore are restricted to Owner/Admin and remain workspace-scoped; archive/restore are idempotent and maintain `ArchivedAtUtc`. Service tests cover owner membership creation, workspace isolation, project creation, role denial, owner protection, project-access revocation, and project-member subset enforcement. Still pending: workspace member/invitation lifecycle, project member management and subset validation for all mutation paths, edit/archive endpoints, migrations, and live SQL Server verification. The database-level model cannot alone guarantee that a project member also belongs to the owning workspace; that invariant must be enforced transactionally in the service layer.\n\n## Verified database migration readiness gate (2026-12-11)

A fresh recursive inspection of the current `main` tree confirms that **no EF Core migration files or model snapshot are present anywhere in the repository**. In particular, `TaskFlow.Api/Data` currently contains only the configurations, constraint-error helper and `TaskFlowDbContext.cs`; it has no `Migrations` directory. The older scaffold inventory documents migration filenames, but those files are not present in the current Git tree and must not be treated as an applied or available baseline.

The current `Program.cs` registers `UseSqlServer(connectionString)` but does not call `Database.Migrate()` or `MigrateAsync()`. The test suite now inspects the EF model with the SQL Server provider (without opening a database connection), while the latest verified CI run #72 on commit `053b112` passed the API build, 98 backend module tests and 18 frontend API-adapter tests ([run #72](https://github.com/abdelrhman-elmsawy/TaskFlow/actions/runs/48680250042)). CI still does not provision SQL Server, apply migrations, or prove live database behavior. Therefore CI green is **not** SQL Server schema/runtime verification.

**Gate:** do not hand-author an initial Identity migration or add a Clients-only migration until the project lead/Mostafa confirms the canonical Identity schema, migration ownership, and shared database baseline. Once approved, generate migrations with EF tooling from the actual current model, inspect the generated SQL, apply to a disposable SQL Server database, and verify constraints/indexes and rollback before marking this gate complete.

## Client-to-project access grants (2026-12-11)\n\nAdded the explicit `ClientProjectAccess` persistence model and workspace-admin API. Grants require an active client and active project in the same workspace; duplicate active grants conflict, revoked grants can be reactivated, and revocation is idempotent. Access reads and mutations are scoped to workspace Owner/Admin. Tests cover grant/revoke/reactivate, cross-workspace rejection, and role denial. This is the internal grant layer only; client Identity mapping and portal read authorization remain separate gates.\n\n## Deliverables persistence foundation (2026-12-11)\n\nAdded the Deliverable, immutable metadata-oriented DeliverableVersion, DeliverableReview, and ChangeRequest entities with SQL Server configurations. The model constrains lifecycle/review/change-request states, positive version and file sizes, unique per-deliverable version numbers, unique storage keys, and idempotent review keys. Model tests inspect those constraints. A private local file-storage adapter is also present: opaque GUID keys, content hashing, bounded streaming writes, path-traversal rejection, and a hard check that storage is outside the web root. Tests cover save/read/delete, size-limit cleanup, invalid keys, and web-root isolation. Deliverable services and internal endpoints now cover create/list/read/update drafts, private version upload/download, submission, and Owner/Admin publication. Writes require workspace/project authorization and an active ClientProjectAccess grant; file uploads are limited to 50 MB and an extension/MIME allow-list with basic signature/package checks. Client-facing DTO isolation and client reviewer authentication are not implemented yet; internal DeliverableResponse includes internal notes and must not be reused in the portal. Migrations and live SQL Server verification remain pending.\n\n## Client reviews and change requests (2026-12-11)\n\nClient users with an active ClientUser mapping and active ClientProjectAccess can now review a published version with `approved`, `changes-requested`, or `rejected`. Review submission uses a caller-supplied idempotency key, rejects conflicting reuse, records a ChangeRequest for requested changes, updates the deliverable state, and writes a non-sensitive client activity event in the same SaveChanges operation. Deliverable uses SQL Server rowversion for concurrent review protection. Client portal read models continue exposing published artifacts after a decision while a new draft version is being prepared; internal notes remain excluded.\n\n## Change request handling and client activity (2026-12-11)\n\nInternal project Owner/Admin/Member users can list and transition open change requests to resolved/rejected, with idempotent repeated final transitions and conflict protection against changing an already-final state. Deliverable publication and client review decisions emit project-scoped activity events. The client portal activity feed only returns published/approved/changes-requested/rejected events for currently active client-user mappings and currently granted active projects; event metadata and internal notes are not exposed.\n\n## Verified 16-screen API coverage map (2026-12-11)

This map was checked against the current frontend page scripts, `frontend/js/services/api/clients-service.js`, the three Clients controllers, and the module contract. "Connected" means a real adapter method and matching backend route exist; it does not mean end-to-end sign-in or authoritative membership is complete.

| # | Screen | Current API/UI evidence | State | Remaining gate |
|---:|---|---|---|---|
| 01 | Clients list | `clients.list` → GET clients; archive/restore actions have POST routes | Connected | Identity session + Ahmed membership authorization |
| 02 | Add client | `clients.create` → POST clients | Connected | Identity session + Ahmed membership authorization |
| 03 | Client details | `clients.get`, contacts list/mutations, activity paging | Connected | Identity session + authoritative membership |
| 04 | Edit client | `clients.get/update/archive/restore` | Connected | Identity session + authoritative membership |
| 05 | Invite client | UI loads the client but explicitly does not send an invitation | Blocked | Mostafa Identity mapping/email + Ahmed project-access contract |
| 06 | Client portal dashboard | No portal API adapter/controller exists | Blocked | Mostafa identity + Ahmed grants + approved read projections |
| 07 | Client project overview | No client-project access endpoint exists | Blocked | Ahmed project/workspace ownership and grant contract |
| 08 | Client milestones | No client-facing milestone API exists | Blocked | Ahd-approved client-visible milestone projection + project grants |
| 09 | Deliverables list | No Deliverables module/API exists | Blocked | Ahmed project authorization; approved lifecycle contract |
| 10 | Deliverable details | No Deliverables module/API exists | Blocked | Project grants + safe client-visible projection |
| 11 | Submit deliverable | No upload/submit endpoint exists | Blocked | Mostafa private file-storage adapter + Ahmed project ownership |
| 12 | Deliverable versions | No version endpoint or private file adapter exists | Blocked | Mostafa storage + immutable version policy |
| 13 | Deliverable review | No review/approval endpoint exists | Blocked | Deliverable lifecycle + project/client authorization |
| 14 | Change requests list | No ChangeRequest module/API exists | Blocked | Deliverable lifecycle + authorized project scope |
| 15 | Change request details | No ChangeRequest module/API exists | Blocked | Same as screen 14; ownership and concurrency rules |
| 16 | Client activity | `clients.activity` → GET client activity with paging | Connected | Identity session + authoritative membership |

### Integration findings from the actual adapter

- The adapter intentionally rejects calls until a real in-memory access-token provider and active-workspace provider are configured. It does not contain a fake login or token fallback.
- The Clients pages currently use the real API adapter; the invitation page is explicitly informational and does not create or send invitations.
- The current detail page exposes internal client notes only in the internal Clients workspace UI. These notes must never be reused in Client Portal projections.
- Project-picker UI helpers are presentation-only; they do not prove that project grants or project APIs exist.
- Existing routes compare the authenticated workspace claim with the route workspace. They still require authoritative membership/permission integration before production authorization is considered complete.

## Ordered execution stages

| Stage | Priority | Scope | Exit criteria |
|---|---|---|---|
| 01 | P0 | Map all 16 client/deliverable/portal screens to real UI actions, API contracts, permissions and statuses | Screen-to-endpoint matrix based on actual files, not prompt assumptions |
| 02 | P0 | Client/contact model and validation | Workspace-scoped Client model, normalized contact email, privacy-safe validation and uniqueness decision |
| 03 | P0 | Client CRUD and internal management | Authorized list/create/read/update/archive, SQL paging/filtering, tests |
| 04 | P1 | Client invitation and Identity mapping | Single-use hashed token, expiry/revocation, enumeration-safe behavior, coordinated email/Identity integration |
| 05 | P0 | ClientProjectAccess and portal authorization | Explicit client-project grants, workspace/project consistency, revoke-safe resource authorization |
| 06 | P0 | Deliverable core model and lifecycle | Draft/submitted/published state transitions, project ownership checks, safe portal visibility |
| 07 | P1 | Deliverable versions and secure file handling | Immutable version records, private storage adapter, upload validation, authorized downloads |
| 08 | P0 | Reviews, approvals and change requests | Authenticated reviewer identity, concurrency-safe decisions, repeat-action conflict handling |
| 09 | P0 | Client portal read model isolation | Portal projections restricted to granted projects and published deliverables; no internal tasks/notes |
| 10 | P1 | Notifications, activity and audit | Append-only activity events and agreed notification integration |
| 11 | P1 | Security and integration tests | Cross-client, cross-workspace, revoked grant, unpublished version, file access and concurrent review tests |
| 12 | P1 | Frontend hookup and demo | All real UI interactions connected; loading, empty, validation and 401/403/404/409 states handled |

## Candidate implementation paths (confirm against actual source)

```text
TaskFlow.Api/Modules/Clients/Entities/
TaskFlow.Api/Modules/Clients/DTOs/
TaskFlow.Api/Modules/Clients/Validators/
TaskFlow.Api/Modules/Clients/Services/
TaskFlow.Api/Modules/Clients/Controllers/
TaskFlow.Api/Modules/Deliverables/Entities/
TaskFlow.Api/Modules/Deliverables/DTOs/
TaskFlow.Api/Modules/Deliverables/Validators/
TaskFlow.Api/Modules/Deliverables/Services/
TaskFlow.Api/Modules/Deliverables/Controllers/
TaskFlow.Api/Modules/ClientPortal/DTOs/
TaskFlow.Api/Modules/ClientPortal/Services/
TaskFlow.Api/Modules/ClientPortal/Controllers/
TaskFlow.Api/Data/Configurations/
TaskFlow.Api.Tests/Modules/Clients/
TaskFlow.Api.Tests/Modules/Deliverables/
TaskFlow.Api.Tests/Modules/ClientPortal/
```

These are planning paths only; align them with the actual project structure before creating source files.

## Acceptance gates for every stage
- Build and tests are actually run; preserve raw logs or CI run links.
- Positive, validation, unauthenticated, forbidden, cross-tenant, and stage-specific edge cases are covered.
- 401/403/404/409 behavior is consistent and safe.
- Tenant/resource authorization is performed before projecting list/read results.
- No secrets, token plaintext, public storage paths, or private client data leak.
- API JSON, docs, and Vanilla JS integration remain aligned.
- Migration impact and rollback plan are documented; the lead coordinates shared database migration.
- No TODO/stub is reported as completed functionality.

## Known dependencies / coordination
- Mostafa: authentication, Identity user mapping, email delivery, file storage, notification interfaces and common authorization contracts.
- Ahmed: workspace/project IDs, entities, membership and internal permission contracts.
- Ahd: milestones only through an explicitly approved client-visible projection.
- Alaa: no task data exposed to clients unless an explicit safe projection is agreed.

## Current completion state
- [x] TaskFlow API and shared EF Core/SQL Server foundation present in the repository.
- [x] Client CRUD service/controller and workspace-scoped queries implemented.
- [x] Client archive/restore lifecycle and archive timestamps implemented.
- [x] Client contact list/create/update/delete, normalization, duplicate handling and primary-contact behavior implemented.
- [x] Client activity allow-list, actor attribution, workspace/client scoping and atomic audit-event persistence implemented.
- [x] Client/contact/activity controller and service tests expanded; latest `main` CI build and tests passed.
- [ ] Replace claim-only workspace checks with authoritative membership/permission checks after Ahmed's contracts are available.
- [ ] Implement invitation and Identity mapping after Mostafa's approved Identity/email contracts are available.
- [ ] Implement explicit client-project access after Ahmed's project membership contracts are available.
- [ ] Implement Deliverables, versions, reviews, approvals and change requests with approved private file-storage contracts.
- [ ] Implement isolated Client Portal projections after identity, project-grant and Ahd milestone projection contracts are available.
- [ ] Complete frontend integration, migrations, security tests and end-to-end acceptance for stages 01–12.
