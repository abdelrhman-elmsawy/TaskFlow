# آلاء عصام — Tasks وKanban — Module master contract

## Ownership
All tasks, my tasks, task details, CRUD, Kanban, board customization, subtasks/checklists, comments, attachments, activity history, templates, archive.
Modules: Tasks, Kanban

## Canonical entities
- `TaskItem (avoid conflict with System.Threading.Tasks.Task)`
- `KanbanColumn`
- `TaskAssignee`
- `ChecklistItem`
- `TaskComment`
- `TaskAttachment`
- `TaskActivityEvent`
- `TaskTemplate`

## Suggested API endpoints (proposed, inspect current source and frontend before freezing)
- `GET /api/v1/projects/{id}/tasks`
- `POST /api/v1/projects/{id}/tasks`
- `GET /api/v1/tasks/my`
- `PATCH /api/v1/tasks/{id}`
- `PATCH /api/v1/tasks/{id}/move`
- `GET /api/v1/projects/{id}/board`
- `POST /api/v1/projects/{id}/columns`
- `POST /api/v1/tasks/{id}/comments`
- `POST /api/v1/tasks/{id}/attachments`
- `POST /api/v1/tasks/{id}/archive`

## Cross-team dependencies
- Ahmed owns WorkspaceId, ProjectId, membership and per-project access
- Mostafa provides current user and file storage contract
- Ahd consumes task status, dates and task identifiers for Gantt/time
- Eman can reference project deliverables but cannot read private tasks from client portal

## Critical hard constraints
- Resource-level authorization: validate current project access on EVERY task/column/comment/attachment query, including nested IDs.
- Edge cases: race on reorder, invalid assignee, archived task, comment author, unsafe binary.
- Cross-check frontend screens: all/my tasks, task details, Kanban drag-drop, checklist, comments and attachments.
- Single `TaskFlowDbContext`/Identity/Guid; no competing tables for cross-owner entities.
- No `TODO` pretending to be a finished API. Provide tests and actual running instructions.

## How to invoke each prompt
Attach this file + `00_GLOBAL_RULES_AND_CONTRACTS.md` + current relevant project source and module spec. Run prompts sequentially from `01_MODULE_EXECUTION_PROMPTS`, then screen acceptance prompts from `02_SCREEN_BY_SCREEN_PROMPTS`.
