# Acceptance and handoff checklist — أحمد رضا — Workspaces وProjects

## Required demo
- [ ] `GET /api/v1/workspaces` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/workspaces` authorization and valid positive/negative request tested
- [ ] `PATCH /api/v1/workspaces/{id}` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/workspaces/{id}/members` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/workspaces/{id}/invitations` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/invitations/{token}/accept` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/workspaces/{id}/projects` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/workspaces/{id}/projects` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/projects/{id}` authorization and valid positive/negative request tested
- [ ] `PATCH /api/v1/projects/{id}` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/projects/{id}/archive` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/projects/{id}/restore` authorization and valid positive/negative request tested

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
- [ ] `workspaces-list` backend flow verified against actual frontend source
- [ ] `workspace-overview` backend flow verified against actual frontend source
- [ ] `create-workspace` backend flow verified against actual frontend source
- [ ] `workspace-settings` backend flow verified against actual frontend source
- [ ] `workspace-members` backend flow verified against actual frontend source
- [ ] `workspace-invitations` backend flow verified against actual frontend source
- [ ] `projects-list` backend flow verified against actual frontend source
- [ ] `create-project` backend flow verified against actual frontend source
- [ ] `project-overview` backend flow verified against actual frontend source
- [ ] `edit-project` backend flow verified against actual frontend source
- [ ] `project-settings` backend flow verified against actual frontend source
- [ ] `project-members` backend flow verified against actual frontend source
- [ ] `project-templates` backend flow verified against actual frontend source
- [ ] `archived-projects` backend flow verified against actual frontend source
