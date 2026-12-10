# 12 — Team Ownership, 6-Day Delivery Sprint

| Owner | Owned modules | Inputs from others | Required deliverable |
|---|---|---|---|
| Mostafa | Auth, Users, Common, Notifications, Search, Dashboard, Public; API integrations | all | login/profile, foundation, role enforcement infrastructure, migrations & merge |
| Ahmed | Workspaces, Projects | User ID, policies | CRUD, invite, workspace/project member roles, archive/restore |
| Alaa | Tasks, Kanban | ProjectId, project permissions | CRUD, board, checklists, comments, attachments metadata |
| Ahd | TimeTracking, Calendar, Gantt, Reports | TaskId, ProjectId | timer, entries, timesheets, basic reporting, calendar/gantt read models |
| Eman | Clients, Deliverables, ClientPortal | UserId, ProjectId | clients, sharing, deliverable publish/review/portal |

## Sprint board
**Day 1:** freeze database ids/enums/API contracts; compile skeleton; migrations for identity + core entities; protect main branch.
**Day 2:** parallel core CRUD, auth sign in, workspace/projects, tasks, time, clients.
**Day 3:** authorizations + invitations + board, timer/report, versions/review.
**Day 4:** merge, migrations resolve, full API smoke tests, fix broken cross-module calls.
**Day 5:** each member wires own Vanilla JS pages to API; negative security tests.
**Day 6:** full demo journey, test fixes, demo data, deployment checklist, freeze; optional day 7 bug buffer only.

## Pull request rule
One feature at a time; all SQL migrations reviewed by Mostafa to avoid snapshot collisions; feature owner tests API and frontend. Every morning integration build; every evening smoke test; communicate blockers immediately.

## Minimal realistic MVP
Keep advanced dependency cycles, real-time websockets, OAuth, export, complex analytics and external production mail/storage as follow-ons if needed. Preserve critical authentication, tenant isolation and client privacy even under deadline.
