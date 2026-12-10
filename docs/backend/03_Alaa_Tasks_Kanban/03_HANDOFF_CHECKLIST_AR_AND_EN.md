# Acceptance and handoff checklist — آلاء عصام — Tasks وKanban

## Required demo
- [ ] `GET /api/v1/projects/{id}/tasks` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/projects/{id}/tasks` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/tasks/my` authorization and valid positive/negative request tested
- [ ] `PATCH /api/v1/tasks/{id}` authorization and valid positive/negative request tested
- [ ] `PATCH /api/v1/tasks/{id}/move` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/projects/{id}/board` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/projects/{id}/columns` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/tasks/{id}/comments` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/tasks/{id}/attachments` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/tasks/{id}/archive` authorization and valid positive/negative request tested

## Cross-cutting gates
- [ ] `dotnet build` successful on actual .NET 10 SDK, result recorded.
- [ ] Tests run: pass/fail and exact commands provided.
- [ ] No duplicate `DbContext` / Identity user / cross-owner tables.
- [ ] No unauthorized workspace or client disclosure.
- [ ] No hard-coded secrets, token plaintext or unsafe files.
- [ ] Each API has consistent JSON/status/error contract.
- [ ] CRUD persistence observed across restart when applicable.
- [ ] SQL indexes/unique FKs and migrations reviewed with team lead.
- [ ] Frontend integrates and handles 401/403/404/409, loading, empty and validation states.
- [ ] README/PR lists files changed, assumptions, remaining tasks.

## Frontend screen coverage
- [ ] `all-tasks` backend flow verified against actual frontend source
- [ ] `my-tasks` backend flow verified against actual frontend source
- [ ] `task-details` backend flow verified against actual frontend source
- [ ] `create-task` backend flow verified against actual frontend source
- [ ] `edit-task` backend flow verified against actual frontend source
- [ ] `kanban-board` backend flow verified against actual frontend source
- [ ] `board-settings` backend flow verified against actual frontend source
- [ ] `task-checklists` backend flow verified against actual frontend source
- [ ] `task-comments` backend flow verified against actual frontend source
- [ ] `task-attachments` backend flow verified against actual frontend source
- [ ] `task-activity` backend flow verified against actual frontend source
- [ ] `task-templates` backend flow verified against actual frontend source
- [ ] `archived-tasks` backend flow verified against actual frontend source
