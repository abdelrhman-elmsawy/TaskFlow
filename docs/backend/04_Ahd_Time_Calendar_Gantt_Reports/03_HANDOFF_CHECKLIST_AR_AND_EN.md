# Acceptance and handoff checklist — عهد عمار — Time Tracking وCalendar وGantt وReports

## Required demo
- [ ] `GET /api/v1/timer/active` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/timer/start` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/timer/pause` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/timer/resume` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/timer/stop` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/time-entries` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/time-entries` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/timesheets` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/calendar/events` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/calendar/events` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/projects/{id}/gantt` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/reports/overview` authorization and valid positive/negative request tested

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
- [ ] `time-tracking-dashboard` backend flow verified against actual frontend source
- [ ] `active-timer` backend flow verified against actual frontend source
- [ ] `time-entries` backend flow verified against actual frontend source
- [ ] `manual-time-entry` backend flow verified against actual frontend source
- [ ] `timesheets` backend flow verified against actual frontend source
- [ ] `calendar` backend flow verified against actual frontend source
- [ ] `create-calendar-event` backend flow verified against actual frontend source
- [ ] `gantt-chart` backend flow verified against actual frontend source
- [ ] `milestones` backend flow verified against actual frontend source
- [ ] `task-dependencies` backend flow verified against actual frontend source
- [ ] `reports-overview` backend flow verified against actual frontend source
- [ ] `project-progress-report` backend flow verified against actual frontend source
- [ ] `time-tracking-report` backend flow verified against actual frontend source
- [ ] `team-workload-report` backend flow verified against actual frontend source
- [ ] `productivity-report` backend flow verified against actual frontend source
