# Ahmed — Workspaces & Projects

**Existing scaffold modules:** Workspaces, Projects

**Status:** file names exist in scaffold; non-empty implementation must be verified individually.

## Feature work
- Workspace list/create/overview/settings/archive/restore, timezone/currency, role and owner operations.
- Workspace member list, invite by email, revoke/resend/accept, avoid duplicate membership and protect last owner.
- Project list/create/detail/settings/members/archive/restore; workspace link, project visibility, status/date validation, activity feed.
- Optional templates and drafts when time allows; scoped search/filter/pagination.

## Core entities
`Workspace`, `WorkspaceMember`, `WorkspaceInvitation`, `Project`, `ProjectMember`, `ProjectActivityEvent`, optional `ProjectTemplate`.

## Required tests
Owner membership atomic creation, access denial between workspaces, duplicate invitations, token expiry/replay, role changes, last owner guard, project belongs to workspace, restore retains original identifier, archived project restrictions.

## Coordination
Workspace and Project GUIDs + membership APIs are a shared dependency for Alaa, Ahd and Eman. Freeze contracts early; never trust Owner/Admin label sent by frontend.

## Files in supplied scaffold
- `Modules/Workspaces/Controllers/WorkspaceArchiveController.cs` — EMPTY placeholder
- `Modules/Workspaces/Controllers/WorkspaceInvitationsController.cs` — EMPTY placeholder
- `Modules/Workspaces/Controllers/WorkspaceMembersController.cs` — EMPTY placeholder
- `Modules/Workspaces/Controllers/WorkspaceSettingsController.cs` — EMPTY placeholder
- `Modules/Workspaces/Controllers/WorkspacesController.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/AcceptWorkspaceInvitationRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/ArchiveWorkspaceRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/ChangeWorkspaceMemberRoleRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/CreateWorkspaceRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/InviteWorkspaceMemberRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/UpdateWorkspaceRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/UpdateWorkspaceSettingsRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/WorkspaceDetailsResponse.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/WorkspaceInvitationResponse.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/WorkspaceListRequest.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/WorkspaceMemberResponse.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/WorkspaceResponse.cs` — EMPTY placeholder
- `Modules/Workspaces/DTOs/WorkspaceSummaryResponse.cs` — EMPTY placeholder
- `Modules/Workspaces/Entities/Workspace.cs` — EMPTY placeholder
- `Modules/Workspaces/Entities/WorkspaceInvitation.cs` — EMPTY placeholder
- `Modules/Workspaces/Entities/WorkspaceMember.cs` — EMPTY placeholder
- `Modules/Workspaces/Entities/WorkspaceSettings.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/IWorkspaceInvitationService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/IWorkspaceMemberService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/IWorkspaceService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/IWorkspaceSettingsService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/WorkspaceInvitationService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/WorkspaceMemberService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/WorkspaceService.cs` — EMPTY placeholder
- `Modules/Workspaces/Services/WorkspaceSettingsService.cs` — EMPTY placeholder
- `Modules/Workspaces/Validators/CreateWorkspaceRequestValidator.cs` — EMPTY placeholder
- `Modules/Workspaces/Validators/InviteWorkspaceMemberRequestValidator.cs` — EMPTY placeholder
- `Modules/Workspaces/Validators/UpdateWorkspaceRequestValidator.cs` — EMPTY placeholder
- `Modules/Projects/Controllers/ProjectActivityController.cs` — EMPTY placeholder
- `Modules/Projects/Controllers/ProjectArchiveController.cs` — EMPTY placeholder
- `Modules/Projects/Controllers/ProjectMembersController.cs` — EMPTY placeholder
- `Modules/Projects/Controllers/ProjectSettingsController.cs` — EMPTY placeholder
- `Modules/Projects/Controllers/ProjectsController.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/AddProjectMemberRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ArchiveProjectRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ChangeProjectMemberAccessRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/CreateProjectRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ProjectActivityResponse.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ProjectDetailsResponse.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ProjectListRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ProjectMemberResponse.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ProjectResponse.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/ProjectSummaryResponse.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/RestoreProjectRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/UpdateProjectRequest.cs` — EMPTY placeholder
- `Modules/Projects/DTOs/UpdateProjectSettingsRequest.cs` — EMPTY placeholder
- `Modules/Projects/Entities/Project.cs` — EMPTY placeholder
- `Modules/Projects/Entities/ProjectActivity.cs` — EMPTY placeholder
- `Modules/Projects/Entities/ProjectMember.cs` — EMPTY placeholder
- `Modules/Projects/Services/IProjectActivityService.cs` — EMPTY placeholder
- `Modules/Projects/Services/IProjectArchiveService.cs` — EMPTY placeholder
- `Modules/Projects/Services/IProjectMemberService.cs` — EMPTY placeholder
- `Modules/Projects/Services/IProjectService.cs` — EMPTY placeholder
- `Modules/Projects/Services/ProjectActivityService.cs` — EMPTY placeholder
- `Modules/Projects/Services/ProjectArchiveService.cs` — EMPTY placeholder
- `Modules/Projects/Services/ProjectMemberService.cs` — EMPTY placeholder
- `Modules/Projects/Services/ProjectService.cs` — EMPTY placeholder
- `Modules/Projects/Validators/AddProjectMemberRequestValidator.cs` — EMPTY placeholder
- `Modules/Projects/Validators/CreateProjectRequestValidator.cs` — EMPTY placeholder
- `Modules/Projects/Validators/UpdateProjectRequestValidator.cs` — EMPTY placeholder

## Definition of Done
Controller + request/response DTOs + service + entity/config + authorization + validation + migration (if relevant) + OpenAPI + tests + frontend smoke test; no silent mock substitutions.
