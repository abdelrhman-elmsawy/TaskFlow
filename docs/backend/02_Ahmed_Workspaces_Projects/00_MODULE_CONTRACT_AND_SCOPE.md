# أحمد رضا — Workspaces وProjects — Module master contract

## Ownership
Workspace lifecycle, owner/admin/member/viewer membership, invitations, project lifecycle, project member access, archive/restore, project activity and optional templates.
Modules: Workspaces, Projects

## Canonical entities
- `Workspace`
- `WorkspaceSettings`
- `WorkspaceMember`
- `WorkspaceInvitation`
- `Project`
- `ProjectMember`
- `ProjectActivityEvent`
- `ProjectTemplate (optional)`

## Suggested API endpoints (proposed, inspect current source and frontend before freezing)
- `GET /api/v1/workspaces`
- `POST /api/v1/workspaces`
- `PATCH /api/v1/workspaces/{id}`
- `GET /api/v1/workspaces/{id}/members`
- `POST /api/v1/workspaces/{id}/invitations`
- `POST /api/v1/invitations/{token}/accept`
- `GET /api/v1/workspaces/{id}/projects`
- `POST /api/v1/workspaces/{id}/projects`
- `GET /api/v1/projects/{id}`
- `PATCH /api/v1/projects/{id}`
- `POST /api/v1/projects/{id}/archive`
- `POST /api/v1/projects/{id}/restore`

## Cross-team dependencies
- Mostafa owns Identity/current user and global authorization interfaces
- Alaa consumes ProjectId and valid project access
- Ahd consumes Workspace/Project scoped aggregations
- Eman consumes project grants for clients

## Critical hard constraints
- Resource-level authorization: owner/admin/member/viewer is contextual, last owner cannot be removed; project members subset of workspace members.
- Edge cases: duplicate invite, expired token, archived project, role escalation, cross-tenant lookups.
- Cross-check frontend screens: workspace tiles/forms, workspace members/invitations, project lists/settings/archive.
- Single `TaskFlowDbContext`/Identity/Guid; no competing tables for cross-owner entities.
- No `TODO` pretending to be a finished API. Provide tests and actual running instructions.

## How to invoke each prompt
Attach this file + `00_GLOBAL_RULES_AND_CONTRACTS.md` + current relevant project source and module spec. Run prompts sequentially from `01_MODULE_EXECUTION_PROMPTS`, then screen acceptance prompts from `02_SCREEN_BY_SCREEN_PROMPTS`.
