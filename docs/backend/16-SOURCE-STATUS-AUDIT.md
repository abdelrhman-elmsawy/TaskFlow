# 16 — Uploaded Source Status (inspected archive)

This audit reports **file presence and byte length**, not functional correctness or test execution.

- Total backend scoped project files excluding bin/obj: **434**.
- Empty C# placeholder files: **411**.
- Non-empty C# files: **17**.
- `Program.cs` length: **3076 bytes**; `TaskFlowDbContext.cs`: **803 bytes**.

## Notable non-empty C# files
- `Common/Authorization/Permissions.cs` (1608 bytes)
- `Common/Authorization/PermissionService.cs` (3424 bytes)
- `Common/Interfaces/ICurrentUserService.cs` (188 bytes)
- `Common/Interfaces/IEmailService.cs` (247 bytes)
- `Common/Interfaces/IFileStorageService.cs` (507 bytes)
- `Common/Middleware/GlobalExceptionMiddleware.cs` (1343 bytes)
- `Common/Responses/ApiError.cs` (460 bytes)
- `Common/Responses/ApiResponse.cs` (899 bytes)
- `Common/Responses/PagedResult.cs` (775 bytes)
- `Controllers/WeatherForecastController.cs` (832 bytes)
- `Data/Migrations/20261205225013_InitialIdentitySchema.cs` (10601 bytes)
- `Data/Migrations/20261205225013_InitialIdentitySchema.Designer.cs` (11051 bytes)
- `Data/Migrations/TaskFlowDbContextModelSnapshot.cs` (10936 bytes)
- `Data/TaskFlowDbContext.cs` (803 bytes)
- `Infrastructure/Identity/ApplicationUser.cs` (277 bytes)
- `Program.cs` (3076 bytes)
- `WeatherForecast.cs` (292 bytes)

## Zero-length controller placeholders (NOT implemented)
- `Modules/Auth/Controllers/AuthController.cs`
- `Modules/Auth/Controllers/SessionsController.cs`
- `Modules/Calendar/Controllers/CalendarController.cs`
- `Modules/Calendar/Controllers/CalendarEventsController.cs`
- `Modules/ClientPortal/Controllers/ClientPortalController.cs`
- `Modules/ClientPortal/Controllers/ClientPortalDeliverablesController.cs`
- `Modules/ClientPortal/Controllers/ClientPortalProjectsController.cs`
- `Modules/ClientPortal/Controllers/ClientPortalReviewsController.cs`
- `Modules/Clients/Controllers/ClientContactsController.cs`
- `Modules/Clients/Controllers/ClientInvitationsController.cs`
- `Modules/Clients/Controllers/ClientProjectAccessController.cs`
- `Modules/Clients/Controllers/ClientsController.cs`
- `Modules/Dashboard/Controllers/DashboardController.cs`
- `Modules/Deliverables/Controllers/ChangeRequestsController.cs`
- `Modules/Deliverables/Controllers/DeliverableReviewsController.cs`
- `Modules/Deliverables/Controllers/DeliverableVersionsController.cs`
- `Modules/Deliverables/Controllers/DeliverablesController.cs`
- `Modules/Gantt/Controllers/DependenciesController.cs`
- `Modules/Gantt/Controllers/GanttController.cs`
- `Modules/Gantt/Controllers/MilestonesController.cs`
- `Modules/Kanban/Controllers/KanbanColumnsController.cs`
- `Modules/Kanban/Controllers/KanbanController.cs`
- `Modules/Notifications/Controllers/NotificationsController.cs`
- `Modules/Projects/Controllers/ProjectActivityController.cs`
- `Modules/Projects/Controllers/ProjectArchiveController.cs`
- `Modules/Projects/Controllers/ProjectMembersController.cs`
- `Modules/Projects/Controllers/ProjectSettingsController.cs`
- `Modules/Projects/Controllers/ProjectsController.cs`
- `Modules/Public/Controllers/ContactController.cs`
- `Modules/Public/Controllers/PublicContentController.cs`
- `Modules/Reports/Controllers/ProductivityReportsController.cs`
- `Modules/Reports/Controllers/ProjectProgressReportsController.cs`
- `Modules/Reports/Controllers/ReportsController.cs`
- `Modules/Reports/Controllers/TeamWorkloadReportsController.cs`
- `Modules/Reports/Controllers/TimeReportsController.cs`
- `Modules/Search/Controllers/SearchController.cs`
- `Modules/Tasks/Controllers/TaskActivityController.cs`
- `Modules/Tasks/Controllers/TaskAssignmentsController.cs`
- `Modules/Tasks/Controllers/TaskAttachmentsController.cs`
- `Modules/Tasks/Controllers/TaskChecklistsController.cs`
- `Modules/Tasks/Controllers/TaskCommentsController.cs`
- `Modules/Tasks/Controllers/TaskTemplatesController.cs`
- `Modules/Tasks/Controllers/TasksController.cs`
- `Modules/TimeTracking/Controllers/TimeEntriesController.cs`
- `Modules/TimeTracking/Controllers/TimerController.cs`
- `Modules/TimeTracking/Controllers/TimesheetsController.cs`
- `Modules/Users/Controllers/UserPreferencesController.cs`
- `Modules/Users/Controllers/UserSecurityController.cs`
- `Modules/Users/Controllers/UsersController.cs`
- `Modules/Workspaces/Controllers/WorkspaceArchiveController.cs`
- `Modules/Workspaces/Controllers/WorkspaceInvitationsController.cs`
- `Modules/Workspaces/Controllers/WorkspaceMembersController.cs`
- `Modules/Workspaces/Controllers/WorkspaceSettingsController.cs`
- `Modules/Workspaces/Controllers/WorkspacesController.cs`

## Notes
The original snapshot includes existing frontend documentation under `TaskFlow/docs/`. The added backend scaffold contains many zero-byte types; integration readiness must be verified after each type is implemented.
