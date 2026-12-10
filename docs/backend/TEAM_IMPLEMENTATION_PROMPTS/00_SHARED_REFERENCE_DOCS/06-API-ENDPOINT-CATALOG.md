# 06 — Proposed API Endpoint Catalog

**Status:** proposed contracts, not verified implemented endpoints. Route names must be finalized with frontend owners before controllers are written. All routes start with `/api/v1`.

| Domain | Methods and paths | Access / notes |
|---|---|---|
| Auth | POST `/auth/register`, `/auth/login`, `/auth/logout`, `/auth/verify-email`, `/auth/resend-verification`, `/auth/forgot-password`, `/auth/reset-password` | anonymous only as appropriate, generic recovery responses |
| Sessions | GET `/auth/sessions`, DELETE `/auth/sessions/{id}` | current account |
| Users | GET/PATCH `/users/me`, PUT `/users/me/password`, GET/PATCH `/users/me/preferences` | authenticated; no arbitrary user edit |
| Notifications | GET `/notifications`, PATCH `/notifications/{id}/read`, POST `/notifications/read-all` | recipient only |
| Search | GET `/search?q=...&workspaceId=...` | authorization-filtered results |
| Dashboard | GET `/dashboard/overview?workspaceId=...` | workspace member only |
| Workspaces | GET/POST `/workspaces`, GET/PATCH `/workspaces/{id}`, POST `/workspaces/{id}/archive`, POST `/workspaces/{id}/restore` | roles vary by action |
| Workspace members | GET `/workspaces/{id}/members`, PATCH/DELETE `/workspaces/{id}/members/{userId}` | admin/owner write; protect last owner |
| Workspace invitations | GET/POST `/workspaces/{id}/invitations`, POST `/invitations/{token}/accept`, POST `/workspaces/{id}/invitations/{invitationId}/resend`, DELETE `/workspaces/{id}/invitations/{invitationId}` | token not exposed, expiry/replay checks |
| Projects | GET/POST `/workspaces/{id}/projects`, GET/PATCH `/projects/{id}`, POST `/projects/{id}/archive`, POST `/projects/{id}/restore` | scoped to workspace/project |
| Project members | GET/POST `/projects/{id}/members`, PATCH/DELETE `/projects/{id}/members/{userId}` | workspace membership prerequisite |
| Project activity | GET `/projects/{id}/activity` | authorized project reader |
| Kanban | GET `/projects/{id}/board`, POST `/projects/{id}/columns`, PATCH/DELETE `/columns/{id}`, PATCH `/tasks/{id}/move` | atomic move/order |
| Tasks | GET/POST `/projects/{id}/tasks`, GET/PATCH `/tasks/{id}`, POST `/tasks/{id}/archive`, POST `/tasks/{id}/restore`, GET `/tasks/my` | project/member scope |
| Assignees | PUT `/tasks/{id}/assignees` | only valid assignees |
| Checklists | GET/POST `/tasks/{id}/checklists`, POST/PATCH/DELETE `/checklists/{id}/items` | ordered task data |
| Comments | GET/POST `/tasks/{id}/comments`, PATCH/DELETE `/comments/{id}` | author/admin rules |
| Attachments | POST `/tasks/{id}/attachments`, GET `/attachments/{id}/download`, DELETE `/attachments/{id}` | metadata+authorized binary access |
| Task activity/templates | GET `/tasks/{id}/activity`, GET/POST `/task-templates` | audit/permissions |
| Time entries | GET/POST `/time-entries`, PATCH/DELETE `/time-entries/{id}` | own entries or manager with scope |
| Timer | GET `/timer/active`, POST `/timer/start`, `/timer/pause`, `/timer/resume`, `/timer/stop` | per-user single active timer |
| Timesheets | GET `/timesheets?from=...&to=...` | scoped aggregate |
| Calendar | GET `/calendar/events`, POST `/calendar/events`, PATCH/DELETE `/calendar/events/{id}` | visibility and date validation |
| Gantt | GET `/projects/{id}/gantt`, GET/POST `/projects/{id}/milestones`, POST `/projects/{id}/dependencies` | check cycles / scope |
| Reports | GET `/reports/overview`, `/reports/project-progress`, `/reports/time`, `/reports/team-workload`, `/reports/productivity` | scoped with date filters |
| Clients | GET/POST `/workspaces/{id}/clients`, GET/PATCH `/clients/{id}`, POST `/clients/{id}/invite` | internal privileged users |
| Client access | GET/POST `/clients/{id}/projects`, DELETE `/clients/{id}/projects/{projectId}` | explicit grants/revocation |
| Deliverables | GET/POST `/projects/{id}/deliverables`, GET/PATCH `/deliverables/{id}`, POST `/deliverables/{id}/versions`, POST `/deliverables/{id}/publish` | internal vs published split |
| Reviews | POST `/deliverables/{id}/reviews`, GET `/deliverables/{id}/reviews`, POST `/deliverables/{id}/change-requests` | authorized client/project reviewer |
| Client portal | GET `/client-portal/projects`, GET `/client-portal/projects/{id}`, GET `/client-portal/deliverables/{id}`, GET `/client-portal/activity` | strict share-scope and published-only DTOs |
| Public | GET `/public/content`, POST `/public/contact` | validate/rate-limit, no auth-only data |

## Example journey
`POST /auth/register` -> email verification -> login -> `POST /workspaces` -> `POST /workspaces/{id}/projects` -> `POST /projects/{id}/tasks` -> `POST /timer/start` / stop -> `POST /workspaces/{id}/clients` -> share project -> publish deliverable -> client review. Each call must use authenticated user identity and scoped authorization, never user-supplied role alone.
