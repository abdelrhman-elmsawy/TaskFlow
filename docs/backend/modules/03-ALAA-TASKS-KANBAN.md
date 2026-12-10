# Alaa — Tasks & Kanban

**Existing scaffold modules:** Tasks, Kanban

**Status:** file names exist in scaffold; non-empty implementation must be verified individually.

## Feature work
- All/My Tasks, task create/detail/edit/archive/restore, priority, due date, status, multi-assignee access checks.
- Kanban board, columns, drag/drop move and deterministic ordering. Validate column belongs to same project.
- Task checklists/items, comments with author edit permissions, private attachments, activity feed, optional templates.

## Core entities
`TaskItem` (avoid collision with `System.Threading.Tasks.Task`), `KanbanColumn`, `TaskAssignee`, `TaskChecklist`, `TaskChecklistItem`, `TaskComment`, `TaskAttachment`, `TaskActivityEvent`, optional `TaskTemplate`.

## Required tests
Wrong project/column association; viewer cannot edit; outsider cannot be assigned; task move order; checklist completion; comment unauthorized editing; file type/size/permission; archived tasks excluded in normal lists.

## Coordination
Depend on Ahmed's ProjectId and project membership service. Provide TaskId/status/dates to Ahd for time/calendar/report aggregations.

## Files in supplied scaffold
- `Modules/Tasks/Controllers/TaskActivityController.cs` — EMPTY placeholder
- `Modules/Tasks/Controllers/TaskAssignmentsController.cs` — EMPTY placeholder
- `Modules/Tasks/Controllers/TaskAttachmentsController.cs` — EMPTY placeholder
- `Modules/Tasks/Controllers/TaskChecklistsController.cs` — EMPTY placeholder
- `Modules/Tasks/Controllers/TaskCommentsController.cs` — EMPTY placeholder
- `Modules/Tasks/Controllers/TaskTemplatesController.cs` — EMPTY placeholder
- `Modules/Tasks/Controllers/TasksController.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/AddCommentRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/AssignTaskRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/ChangeTaskStatusRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/ChecklistItemRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/ChecklistItemResponse.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/CommentResponse.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/CreateTaskRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/CreateTaskTemplateRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/MoveTaskRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/TaskActivityResponse.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/TaskAttachmentResponse.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/TaskDetailsResponse.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/TaskListRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/TaskResponse.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/UpdateCommentRequest.cs` — EMPTY placeholder
- `Modules/Tasks/DTOs/UpdateTaskRequest.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskActivity.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskAssignee.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskAttachment.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskChecklistItem.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskComment.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskItem.cs` — EMPTY placeholder
- `Modules/Tasks/Entities/TaskTemplate.cs` — EMPTY placeholder
- `Modules/Tasks/Services/ChecklistService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/IChecklistService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/ITaskActivityService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/ITaskAssignmentService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/ITaskAttachmentService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/ITaskCommentService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/ITaskService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/TaskActivityService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/TaskAssignmentService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/TaskAttachmentService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/TaskCommentService.cs` — EMPTY placeholder
- `Modules/Tasks/Services/TaskService.cs` — EMPTY placeholder
- `Modules/Tasks/Validators/CreateTaskRequestValidator.cs` — EMPTY placeholder
- `Modules/Tasks/Validators/MoveTaskRequestValidator.cs` — EMPTY placeholder
- `Modules/Tasks/Validators/UpdateTaskRequestValidator.cs` — EMPTY placeholder
- `Modules/Kanban/Controllers/KanbanColumnsController.cs` — EMPTY placeholder
- `Modules/Kanban/Controllers/KanbanController.cs` — EMPTY placeholder
- `Modules/Kanban/DTOs/BoardResponse.cs` — EMPTY placeholder
- `Modules/Kanban/DTOs/CreateKanbanColumnRequest.cs` — EMPTY placeholder
- `Modules/Kanban/DTOs/KanbanColumnResponse.cs` — EMPTY placeholder
- `Modules/Kanban/DTOs/MoveKanbanCardRequest.cs` — EMPTY placeholder
- `Modules/Kanban/DTOs/ReorderKanbanColumnsRequest.cs` — EMPTY placeholder
- `Modules/Kanban/Entities/KanbanColumn.cs` — EMPTY placeholder
- `Modules/Kanban/Services/IKanbanService.cs` — EMPTY placeholder
- `Modules/Kanban/Services/KanbanService.cs` — EMPTY placeholder

## Definition of Done
Controller + request/response DTOs + service + entity/config + authorization + validation + migration (if relevant) + OpenAPI + tests + frontend smoke test; no silent mock substitutions.
