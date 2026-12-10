# Eman Backend Implementation Plan

**Repository:** `abdelrhman-elmsawy/TaskFlow`  
**Target branch:** `main`  
**Scope:** Clients, Deliverables, Client Portal  
**Status:** Bootstrap documentation committed; application source not yet available in this repository.

## Important bootstrap finding
The repository was empty at the start of this work. It now contains documentation only. The supplied specification describes an existing TaskFlow source baseline in a separate archive, but that source archive has not been added to this repository. Therefore the exact namespaces, shared response types, `TaskFlowDbContext`, Identity configuration, current `Program.cs`, migrations, and actual frontend integration cannot yet be inspected here. Do not fabricate these dependencies or create a parallel foundation.

## Required foundation handoff
Before feature implementation, import the authoritative TaskFlow application source and shared contracts into this repository, or merge the team-approved backend foundation. Verify, at minimum:
- `TaskFlow.Api` project and target framework (`net10.0`).
- `Program.cs`, middleware order, DI registrations, authentication/session strategy.
- `Data/TaskFlowDbContext.cs`, `ApplicationUser : IdentityUser<Guid>`, Identity configuration, and current migrations.
- Shared `ApiResponse<T>`, `ApiError`, `PagedResult<T>`, `Permissions`, `PermissionService`, `ICurrentUserService`, `IEmailService`, and `IFileStorageService`.
- Existing Workspace/WorkspaceMember/Project/ProjectMember entity namespaces, keys, and permission APIs.
- Relevant frontend HTML/CSS/Vanilla JS and current mock/API calls.

Do not replace shared foundation files or create another DbContext/Identity store. Any migration must be coordinated with the project lead and validated against the shared SQL Server schema.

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
- [x] Correct repository verified; authenticated GitHub owner has Admin/Push access.
- [x] First commit created on `main`.
- [x] Shared rules, start-here, architecture, API conventions and Eman module contract documented.
- [x] This staged implementation plan added.
- [ ] Import authoritative TaskFlow application source/foundation.
- [ ] Inspect and verify build, tests, current UI, migrations and shared contracts.
- [ ] Implement stages 01–12 sequentially with verified commits.
