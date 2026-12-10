# 04 — Database Design, Entities & ERD

## Relationship diagram (proposed)
```mermaid
erDiagram
  APPLICATION_USER ||--o{ WORKSPACE_MEMBER : joins
  WORKSPACE ||--o{ WORKSPACE_MEMBER : contains
  WORKSPACE ||--o{ PROJECT : owns
  PROJECT ||--o{ PROJECT_MEMBER : grants
  APPLICATION_USER ||--o{ PROJECT_MEMBER : participates
  PROJECT ||--o{ TASK : contains
  TASK ||--o{ TASK_ASSIGNEE : assigns
  APPLICATION_USER ||--o{ TASK_ASSIGNEE : receives
  TASK ||--o{ TASK_COMMENT : has
  TASK ||--o{ TASK_CHECKLIST_ITEM : has
  APPLICATION_USER ||--o{ TIME_ENTRY : logs
  TASK ||--o{ TIME_ENTRY : measures
  WORKSPACE ||--o{ CLIENT : manages
  CLIENT ||--o{ CLIENT_PROJECT_ACCESS : accesses
  PROJECT ||--o{ CLIENT_PROJECT_ACCESS : shares
  PROJECT ||--o{ DELIVERABLE : delivers
  DELIVERABLE ||--o{ DELIVERABLE_VERSION : versions
  DELIVERABLE_VERSION ||--o{ DELIVERABLE_REVIEW : reviewed
```

## Baseline identity
`ApplicationUser : IdentityUser<Guid>` with `FullName`, `CreatedAt`; `TaskFlowDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`. Role tables in ASP.NET Identity do NOT represent workspace-local roles; workspace roles are membership metadata.

## Table catalog — proposed columns and constraints
| Table | Columns (besides Id) | Rules |
|---|---|---|
| Workspaces | OwnerId, Name, Type, Description, Slug, TimeZone, Currency, IsArchived, CreatedAt | unique scoped slug, owner membership mandatory |
| WorkspaceMembers | WorkspaceId, UserId, Role, JoinedAt | unique (WorkspaceId, UserId), role enum Owner/Admin/Member/Viewer |
| WorkspaceInvitations | WorkspaceId, EmailNormalized, Role, TokenHash, ExpiresAt, AcceptedAt, RevokedAt | hash token, expire/revoke, prevent duplicate active invitations |
| Projects | WorkspaceId, Name, Description, Status, Visibility, StartDate, DueDate, IsArchived | WorkspaceId FK, start <= due, composite filters |
| ProjectMembers | ProjectId, UserId, AccessLevel | unique (ProjectId, UserId); must be valid workspace member |
| ProjectActivity | ProjectId, ActorId, EventType, EventData, CreatedAt | append-only event log |
| KanbanColumns | ProjectId, Name, Position, WipLimit | unique (ProjectId, Position) if stable ordering strategy |
| Tasks | ProjectId, ColumnId, Title, Description, Status, Priority, DueDate, Position, CreatedById, IsArchived | prevent cross-project ColumnId |
| TaskAssignees | TaskId, UserId | unique (TaskId, UserId) |
| TaskChecklists | TaskId, Title, Position | parent task |
| TaskChecklistItems | ChecklistId, Text, IsCompleted, Position | preserve order |
| TaskComments | TaskId, AuthorId, Body, CreatedAt, UpdatedAt | authorized edit/delete |
| TaskAttachments | TaskId, StorageKey, OriginalFileName, ContentType, FileSize, UploadedById | private storage key, not a public path |
| TaskActivityEvents | TaskId, ActorId, Type, Payload, CreatedAt | audit significant changes |
| TimeEntries | UserId, TaskId?, ProjectId, StartedAtUtc, EndedAtUtc?, DurationMinutes, IsBillable, Description | duration >= 0; scoped to project/task |
| CalendarEvents | WorkspaceId, ProjectId?, Title, StartUtc, EndUtc, Visibility | start < end |
| TaskDependencies | PredecessorTaskId, SuccessorTaskId, Type | no self-link/cycles |
| Milestones | ProjectId, Name, DueAtUtc, Status | due date and scoped access |
| Clients | WorkspaceId, Name, ContactEmail, Status | workspace-scoped |
| ClientUsers | ClientId, UserId | user-client membership, unique pair |
| ClientInvitations | ClientId, Email, TokenHash, ExpiresAt, Status | short-lived single-use invite |
| ClientProjectAccess | ClientId, ProjectId, Status, GrantedById | client and project workspace must match |
| Deliverables | ProjectId, Title, Description, Status, PublishedVersionId? | draft never leaked to portal |
| DeliverableVersions | DeliverableId, VersionNumber, StorageKey, PublishedAt? | unique (DeliverableId, VersionNumber) |
| DeliverableReviews | DeliverableVersionId, ClientUserId, Decision, Comment, ReviewedAt | only authorized reviewers |
| ChangeRequests | DeliverableId, CreatedById, Title, Description, Status, CreatedAt | traceable transition history |
| Notifications | UserId, Type, Payload, IsRead, CreatedAt | recipient-scoped |
| UserPreferences | UserId, Locale, TimeZone, Theme | unique UserId |

## Database conventions
- `Guid` PK for main aggregate entities; consistent `Guid` foreign keys to ASP.NET Identity.
- All indexed lookup/foreign key columns typed consistently. Add `(WorkspaceId, IsArchived)`, `(ProjectId, Status)`, `(UserId, StartedAtUtc)` where profiling justifies.
- Use `RowVersion`/concurrency tokens for assignment/order conflict and settings if simultaneous edits likely.
- `DeleteBehavior.Restrict` for important financial/client relationships, archive rather than cascading accidental data deletion.
- Ensure project-workspace matches on joins, enforce in service and where possible composite constraints.
- `DateTimeOffset`/UTC semantics for time points; use `DateOnly` for date-only deadlines.
- Tenant isolation must be enforced in application queries even if FK is valid.
- Seed demo data only in Development, with non-sensitive credentials generated through secure local workflow.

## Migration order
Identity (existing) -> Workspaces/Members -> Projects/ProjectMembers -> Kanban/Tasks -> Time -> Clients/Access -> Deliverables/Reviews -> cross-cutting Reports/Notifications.
