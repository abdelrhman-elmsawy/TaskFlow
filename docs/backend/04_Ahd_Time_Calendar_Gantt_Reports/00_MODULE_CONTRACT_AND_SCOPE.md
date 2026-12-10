# عهد عمار — Time Tracking وCalendar وGantt وReports — Module master contract

## Ownership
Timer, time entries, timesheets, Calendar CRUD, Gantt task timelines and milestones/dependencies, dashboard reporting and productivity.
Modules: TimeTracking, Calendar, Gantt, Reports

## Canonical entities
- `TimeEntry`
- `TimerSession`
- `CalendarEvent`
- `Milestone`
- `TaskDependency`
- `Report DTOs/aggregates (do not persist by default)`

## Suggested API endpoints (proposed, inspect current source and frontend before freezing)
- `GET /api/v1/timer/active`
- `POST /api/v1/timer/start`
- `POST /api/v1/timer/pause`
- `POST /api/v1/timer/resume`
- `POST /api/v1/timer/stop`
- `GET /api/v1/time-entries`
- `POST /api/v1/time-entries`
- `GET /api/v1/timesheets`
- `GET /api/v1/calendar/events`
- `POST /api/v1/calendar/events`
- `GET /api/v1/projects/{id}/gantt`
- `GET /api/v1/reports/overview`

## Cross-team dependencies
- Mostafa provides UserId and auth scope
- Ahmed provides workspace/project membership and project date windows
- Alaa provides TaskItem IDs, due/status/assignee data
- Eman needs published project milestones only on client portal

## Critical hard constraints
- Resource-level authorization: time data owner scope and manager permissions; reports never leak users across workspaces.
- Edge cases: duplicate active timer, pause/resume race, cross-midnight, DST, Gantt cycles, zero denominators.
- Cross-check frontend screens: timers, entries/timesheets, calendar and report charts.
- Single `TaskFlowDbContext`/Identity/Guid; no competing tables for cross-owner entities.
- No `TODO` pretending to be a finished API. Provide tests and actual running instructions.

## How to invoke each prompt
Attach this file + `00_GLOBAL_RULES_AND_CONTRACTS.md` + current relevant project source and module spec. Run prompts sequentially from `01_MODULE_EXECUTION_PROMPTS`, then screen acceptance prompts from `02_SCREEN_BY_SCREEN_PROMPTS`.
