# Eman Backend Implementation Plan

**Repository:** `abdelrhman-elmsawy/TaskFlow`  
**Target branch:** `main`  
**Scope:** Clients, Deliverables, Client Portal  
**Status:** Substantial backend implementation is now present on main: Clients/Contacts/Activity, Workspace/Project membership foundations, client invitations and mappings, explicit ClientProjectAccess, Deliverables/version upload and private storage, client review/change requests, and isolated Client Portal read models. Remaining work includes final shared Identity registration/login and session integration, frontend hookup, milestone projection, deployment configuration, migrations, and live SQL Server/end-to-end verification.

## Current repository and implementation finding
The repository contains the ASP.NET Core API, EF Core/SQL Server foundation, Workspace/Project entities and services, Eman's client/deliverable/portal backend modules, and automated tests. The latest code CI run on main (#118) passed the Release build, 146 backend tests, and 21 frontend API/UI contract tests.

Important remaining gaps are now shared Identity/session integration, remaining internal Deliverables and Change Request screens, production configuration, authorization hardening, milestones, and database deployment. Invitation creation/acceptance and the Client Portal dashboard are wired to real API routes, but they require the deployment API base URL plus the shared TaskFlowIdentity/TaskFlowWorkspace providers. Invitation acceptance still requires an existing verified Identity account. Client-facing milestones require Ahd's approved projection, and the repository still has no EF migration files or model snapshot. Do not treat successful model tests as proof of a live SQL Server deployment.

The Clients/Contacts/Activity HTTP controllers now require both the active workspace claim and an active WorkspaceMember row, and reject archived workspaces. This prevents a stale workspace claim from retaining access after membership removal. Their underlying services still validate the claim as a second guard; a future shared policy should centralize role-level authorization.

## Required foundation handoff
Before implementing dependent features, verify and integrate the shared runtime implementations. The repository has written architecture and execution specifications, but proposed endpoints and ownership notes in those documents are not themselves executable contracts. Verify, at minimum:
- `TaskFlow.Api` project and target framework (`net10.0`).
- `Program.cs`, middleware order, DI registrations, authentication/session strategy.
- `Data/TaskFlowDbContext.cs`, `ApplicationUser : IdentityUser<Guid>`, Identity configuration, and current migrations.
- Shared `ApiResponse<T>`, `ApiError`, `PagedResult<T>`, `Permissions`, `PermissionService`, `ICurrentUserService`, `IEmailService`, and `IFileStorageService`.
- Existing Workspace/WorkspaceMember/Project/ProjectMember entity namespaces, keys, and permission APIs.
- Relevant frontend HTML/CSS/Vanilla JS and current mock/API calls.

Do not replace shared foundation files or create another DbContext/Identity store. Any migration must be coordinated with the project lead and validated against the shared SQL Server schema.

## Workspace and Project data foundation (2026-12-11)

The first shared-domain implementation is now present on `main`: `Workspace`, `WorkspaceMember`, `Project`, and `ProjectMember`, with SQL Server EF configurations, unique membership constraints, role/status check constraints, restrictive owner/project relationships, model metadata tests, workspace create/list endpoints, and project create/list endpoints. Workspace creation persists the owner membership in the same `SaveChanges`; project creation is restricted to workspace Owner/Admin and adds the creator as a project member. Workspace member listing is membership-scoped; role changes are limited to Owner/Admin, only Owner may assign Admin, and the Owner row cannot be demoted or removed without a dedicated transfer flow. Removing a member revokes their project memberships in the same `SaveChanges`. Project-member management is limited to workspace Owner/Admin, and target users must already be workspace members; reads require workspace membership plus project membership for non-admin users. Project update/archive/restore are restricted to Owner/Admin and remain workspace-scoped; archive/restore are idempotent and maintain `ArchivedAtUtc`. Service tests cover owner membership creation, workspace isolation, project creation, role denial, owner protection, project-access revocation, and project-member subset enforcement. Still pending: workspace invitations, project templates and full frontend hookup, migrations, and live SQL Server verification. The database-level model cannot alone guarantee that a project member also belongs to the owning workspace; the service layer validates that subset invariant when adding members and revokes project memberships when a workspace member is removed.

## Verified database migration readiness gate (2026-12-11)

A fresh recursive inspection of the current `main` tree confirms that **no EF Core migration files or model snapshot are present anywhere in the repository**. In particular, `TaskFlow.Api/Data` currently contains only the configurations, constraint-error helper and `TaskFlowDbContext.cs`; it has no `Migrations` directory. The older scaffold inventory documents migration filenames, but those files are not present in the current Git tree and must not be treated as an applied or available baseline.

The current `Program.cs` registers `UseSqlServer(connectionString)` but does not call `Database.Migrate()` or `MigrateAsync()`. The test suite now inspects the EF model with the SQL Server provider (without opening a database connection), while the latest verified CI run #72 on commit `053b112` passed the API build, 98 backend module tests and 18 frontend API-adapter tests ([run #72](https://github.com/abdelrhman-elmsawy/TaskFlow/actions/runs/48680250042)). CI still does not provision SQL Server, apply migrations, or prove live database behavior. Therefore CI green is **not** SQL Server schema/runtime verification.

**Gate:** do not hand-author an initial Identity migration or add a Clients-only migration until the project lead/Mostafa confirms the canonical Identity schema, migration ownership, and shared database baseline. Once approved, generate migrations with EF tooling from the actual current model, inspect the generated SQL, apply to a disposable SQL Server database, and verify constraints/indexes and rollback before marking this gate complete.

## Client-to-project access grants (2026-12-11)

Added the explicit `ClientProjectAccess` persistence model and workspace-admin API. Grants require an active client and active project in the same workspace; duplicate active grants conflict, revoked grants can be reactivated, and revocation is idempotent. Access reads and mutations are scoped to workspace Owner/Admin. Tests cover grant/revoke/reactivate, cross-workspace rejection, and role denial. Client Identity mapping, active-user checks, and portal read authorization are now integrated with this grant layer. Portal access is denied immediately when either the ClientUser mapping or the ClientProjectAccess grant is inactive.

## Deliverables persistence foundation (2026-12-11)

Added the Deliverable, immutable metadata-oriented DeliverableVersion, DeliverableReview, and ChangeRequest entities with SQL Server configurations. The model constrains lifecycle/review/change-request states, positive version and file sizes, unique per-deliverable version numbers, unique storage keys, and idempotent review keys. Model tests inspect those constraints. A private local file-storage adapter is also present: opaque GUID keys, content hashing, bounded streaming writes, path-traversal rejection, and a hard check that storage is outside the web root. Tests cover save/read/delete, size-limit cleanup, invalid keys, and web-root isolation. Deliverable services and internal endpoints now cover create/list/read/update drafts, private version upload/download, submission, and Owner/Admin publication. Writes require workspace/project authorization and an active ClientProjectAccess grant; file uploads are limited to 50 MB and an extension/MIME allow-list with basic signature/package checks. Client Portal uses separate allow-listed DTOs without internal notes, storage keys, or staff-only metadata. Client reviewer authentication is based on the verified Identity user mapped through ClientUser and active project grant. Migrations and live SQL Server verification remain pending.

## Client reviews and change requests (2026-12-11)

Client users with an active ClientUser mapping and active ClientProjectAccess can review a published version with approved, changes-requested, or rejected. Review submission uses an idempotency key, rejects conflicting reuse, records a ChangeRequest for requested changes, updates deliverable state, and writes a project-scoped activity event in the same SaveChanges operation. Deliverable uses SQL Server rowversion for concurrent review protection. Client Portal continues exposing the published artifact after a decision; internal notes remain excluded. Internal project Owner/Admin/Member users can list and resolve/reject open change requests.

## Change request handling and client activity (2026-12-11)

Internal project Owner/Admin/Member users can list and transition open change requests to resolved/rejected, with idempotent repeated final transitions and conflict protection against changing an already-final state. Deliverable publication and client review decisions emit project-scoped activity events. The client portal activity feed only returns published/approved/changes-requested/rejected events for currently active client-user mappings and currently granted active projects; event metadata and internal notes are not exposed.

## Verified 16-screen API coverage map (2026-12-11)

The backend endpoint coverage below was checked against the current controllers/services. "UI wired" means the existing page calls the real API adapter; end-to-end operation still requires the deployment API base URL and the shared Identity/Workspace providers.

| # | Screen | Backend/API evidence | State | Remaining gate |
|---:|---|---|---|---|
| 01 | Clients list | GET clients, archive/restore; existing API adapter | Connected | Shared session provider and role-specific permission review |
| 02 | Add client | POST clients; existing API adapter | Connected | Shared session provider and role-specific permission review |
| 03 | Client details | GET client, contacts, paginated activity | Connected | Same authorization upgrade |
| 04 | Edit client | GET/update/archive/restore | Connected | Shared session provider and role-specific permission review |
| 05 | Invite client | Create/revoke invitation, accept/decline token, list/revoke ClientUser mapping; select/revoke project grants | UI wired | Configure SMTP/API base URL and real Identity/Workspace providers |
| 06 | Client portal dashboard | List linked clients, projects, deliverables, versions, activity and review | UI wired | Configure API base URL and TaskFlowIdentity access-token provider |
| 07 | Client project overview | GET granted project summary | UI wired with safe project details and published-deliverable count | Add milestone projection |
| 08 | Client milestones | No approved client-facing milestone projection | Blocked | Ahd must expose an explicitly approved safe projection |
| 09 | Deliverables list | Internal workspace list and client portal published list | Portal UI wired | Internal workspace deliverables screen still needed |
| 10 | Deliverable details | Internal details and separate client-safe published detail | Portal UI wired | Internal details screen still needed |
| 11 | Submit deliverable | Private file upload and submit endpoints | Backend ready | Internal upload UI and file-storage deployment config |
| 12 | Deliverable versions | Version list, upload, internal download, client-published download | Portal download wired | Internal version-management UI and storage deployment config |
| 13 | Deliverable review | Client approve/request-changes/reject endpoint | Portal UI wired | Configure Identity provider and run browser acceptance |
| 14 | Change requests list | Internal list endpoint; client review creates change request | Partial | Client-side change-request listing and dedicated UI still needed |
| 15 | Change request details | Internal status endpoint resolves/rejects requests | Partial | Client-facing detail projection and dedicated UI still needed |
| 16 | Client activity | Internal client activity and safe client portal activity feed | Portal UI wired | Configure Identity provider and run browser acceptance |

### Integration findings from the actual adapter

- The API adapter intentionally rejects authenticated calls until the real in-memory access-token provider and active-workspace provider are configured. The invitation and Client Portal pages expect TaskFlowIdentity.getAccessToken(); internal workspace pages additionally expect TaskFlowWorkspace.getActiveWorkspaceId(). Neither provider is implemented in this Eman slice, and there is no fake login or token fallback.
- The Clients pages currently use the real API adapter; the invitation page is explicitly informational and does not create or send invitations.
- The current detail page exposes internal client notes only in the internal Clients workspace UI. These notes must never be reused in Client Portal projections.
- The invitation page now loads the actual Workspace project list and applies/revokes ClientProjectAccess through the server APIs; project access is checked again on every Client Portal request.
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

- [x] ASP.NET Core API, shared EF Core/SQL Server DbContext and existing Identity user entity retained.
- [x] Workspace and Project entities/configurations, creation/list/update/archive/restore paths, and membership role checks implemented.
- [x] Project-member subset invariant enforced; target users must be workspace members.
- [x] Client CRUD, Contacts, primary-contact constraints, archive/restore and activity implemented.
- [x] Client invitations use random one-time tokens with only SHA-256 hashes persisted, expiry, revocation, SMTP delivery, and verified-email acceptance.
- [x] ClientUser mappings can be listed/revoked; revoked mappings can be reinvited.
- [x] ClientProjectAccess grants support same-workspace validation, revoke/reactivate and immediate portal access revocation.
- [x] Deliverable lifecycle, immutable version metadata, private file storage, upload/download, submission and publication implemented.
- [x] Uploads are size-limited, extension/MIME allow-listed, signature checked for supported types, hashed, and stored outside the web root under opaque keys.
- [x] Client Portal read models expose only explicitly granted projects and published deliverables/versions; internal notes and storage keys are excluded.
- [x] Client reviews support approval, requested changes and rejection with idempotency keys and SQL Server rowversion concurrency.
- [x] Change requests can be listed and resolved/rejected by authorized internal workspace/project members.
- [x] Client Portal activity feed filters to safe deliverable events for currently active client-user mappings and active project grants.
- [x] CI #118 on commit 5fd9a63 passed Release build, 146 backend tests and 21 frontend API/UI contract tests (https://github.com/abdelrhman-elmsawy/TaskFlow/actions/runs/48688542902).
- [x] Connect client invitation creation/acceptance/decline and project-grant selection to the real API adapter.
- [x] Connect the Client Portal dashboard to linked-client/project lists, safe project details, published deliverables, version downloads, client reviews, change-request history and safe activity feed.
- [x] Align deliverable file picker with the backend extension/MIME allow-list, show uploads only in allowed lifecycle states, enforce the 50 MB limit client-side, and defer object-URL revocation until downloads start.
- [x] Filter client-visible change-request history to requests attached to published versions only.
- [x] Invalidate invitation details, acceptance and decline when the target client is archived; verify no portal mapping is created.
- [ ] Complete Identity registration/login/session integration with Mostafa; invitation acceptance currently requires an existing verified Identity account and the shared token provider.
- [ ] Configure production SMTP (Email:Smtp settings and Email:ClientInvitationBaseUrl), API base URL meta values, TaskFlowIdentity.getAccessToken, TaskFlowWorkspace.getActiveWorkspaceId, and private file storage root; define retention/backup and malware-scanning operations.
- [ ] Add EF Core migrations only after the project lead/Mostafa confirms the canonical Identity baseline and migration ownership; apply to disposable SQL Server and verify rollback.
- [ ] Build internal Deliverables management screens and client-facing Change Request list/details screens; add client-visible milestones only after Ahd approval.
- [ ] Run live SQL Server integration tests, cross-tenant security tests and end-to-end frontend acceptance for all 16 screens.
