# Ahd — Time Tracking, Calendar, Gantt & Reports

**Existing scaffold modules:** TimeTracking, Calendar, Gantt, Reports

**Status:** file names exist in scaffold; non-empty implementation must be verified individually.

## Feature work
- Time Tracking dashboard; Start/Pause/Resume/Stop active timer; manual time entries; filterable daily/weekly timesheets.
- Calendar events and task deadlines with UTC ISO timestamps and user timezone display semantics.
- Gantt project task timeline, milestone CRUD, optional dependency graph with no cycles.
- Reports: overview, project progress, time, workload, productivity from authorized DB aggregations (no fake values).

## Core entities
`TimeEntry`, `TimerSession` (or TimeEntry status), `CalendarEvent`, `Milestone`, `TaskDependency`; report read-model DTOs (no report tables unless necessary).

## Required tests
Double-active timer prevention; pause/resume accounting; end-before-start invalid; task/project mismatch; time entry access; workspace report isolation; date-range filters; Gantt cycle detection if shipped.

## Coordination
Consumes ProjectId from Ahmed and TaskId/status/date from Alaa. Publish report metric definitions before dashboard frontend integration.

## Files in supplied scaffold
- `Modules/TimeTracking/Controllers/TimeEntriesController.cs` — EMPTY placeholder
- `Modules/TimeTracking/Controllers/TimerController.cs` — EMPTY placeholder
- `Modules/TimeTracking/Controllers/TimesheetsController.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/ActiveTimerResponse.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/CreateTimeEntryRequest.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/StartTimerRequest.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/StopTimerRequest.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/TimeEntryListRequest.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/TimeEntryResponse.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/TimesheetQueryRequest.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/TimesheetResponse.cs` — EMPTY placeholder
- `Modules/TimeTracking/DTOs/UpdateTimeEntryRequest.cs` — EMPTY placeholder
- `Modules/TimeTracking/Entities/TimeEntry.cs` — EMPTY placeholder
- `Modules/TimeTracking/Entities/TimerSession.cs` — EMPTY placeholder
- `Modules/TimeTracking/Services/ITimeEntryService.cs` — EMPTY placeholder
- `Modules/TimeTracking/Services/ITimerService.cs` — EMPTY placeholder
- `Modules/TimeTracking/Services/ITimesheetService.cs` — EMPTY placeholder
- `Modules/TimeTracking/Services/TimeEntryService.cs` — EMPTY placeholder
- `Modules/TimeTracking/Services/TimerService.cs` — EMPTY placeholder
- `Modules/TimeTracking/Services/TimesheetService.cs` — EMPTY placeholder
- `Modules/TimeTracking/Validators/CreateTimeEntryRequestValidator.cs` — EMPTY placeholder
- `Modules/TimeTracking/Validators/StartTimerRequestValidator.cs` — EMPTY placeholder
- `Modules/Calendar/Controllers/CalendarController.cs` — EMPTY placeholder
- `Modules/Calendar/Controllers/CalendarEventsController.cs` — EMPTY placeholder
- `Modules/Calendar/DTOs/CalendarItemResponse.cs` — EMPTY placeholder
- `Modules/Calendar/DTOs/CalendarQueryRequest.cs` — EMPTY placeholder
- `Modules/Calendar/DTOs/CreateCalendarEventRequest.cs` — EMPTY placeholder
- `Modules/Calendar/DTOs/UpdateCalendarEventRequest.cs` — EMPTY placeholder
- `Modules/Calendar/Entities/CalendarEvent.cs` — EMPTY placeholder
- `Modules/Calendar/Services/CalendarService.cs` — EMPTY placeholder
- `Modules/Calendar/Services/ICalendarService.cs` — EMPTY placeholder
- `Modules/Gantt/Controllers/DependenciesController.cs` — EMPTY placeholder
- `Modules/Gantt/Controllers/GanttController.cs` — EMPTY placeholder
- `Modules/Gantt/Controllers/MilestonesController.cs` — EMPTY placeholder
- `Modules/Gantt/DTOs/CreateMilestoneRequest.cs` — EMPTY placeholder
- `Modules/Gantt/DTOs/CreateTaskDependencyRequest.cs` — EMPTY placeholder
- `Modules/Gantt/DTOs/GanttTimelineResponse.cs` — EMPTY placeholder
- `Modules/Gantt/DTOs/MilestoneResponse.cs` — EMPTY placeholder
- `Modules/Gantt/DTOs/TaskDependencyResponse.cs` — EMPTY placeholder
- `Modules/Gantt/DTOs/UpdateMilestoneRequest.cs` — EMPTY placeholder
- `Modules/Gantt/Entities/Milestone.cs` — EMPTY placeholder
- `Modules/Gantt/Entities/TaskDependency.cs` — EMPTY placeholder
- `Modules/Gantt/Services/DependencyService.cs` — EMPTY placeholder
- `Modules/Gantt/Services/GanttService.cs` — EMPTY placeholder
- `Modules/Gantt/Services/IDependencyService.cs` — EMPTY placeholder
- `Modules/Gantt/Services/IGanttService.cs` — EMPTY placeholder
- `Modules/Gantt/Services/IMilestoneService.cs` — EMPTY placeholder
- `Modules/Gantt/Services/MilestoneService.cs` — EMPTY placeholder
- `Modules/Reports/Controllers/ProductivityReportsController.cs` — EMPTY placeholder
- `Modules/Reports/Controllers/ProjectProgressReportsController.cs` — EMPTY placeholder
- `Modules/Reports/Controllers/ReportsController.cs` — EMPTY placeholder
- `Modules/Reports/Controllers/TeamWorkloadReportsController.cs` — EMPTY placeholder
- `Modules/Reports/Controllers/TimeReportsController.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/ChartDataPointResponse.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/ProductivityReportResponse.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/ProjectProgressReportResponse.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/ReportFilterRequest.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/ReportsOverviewResponse.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/TeamWorkloadReportResponse.cs` — EMPTY placeholder
- `Modules/Reports/DTOs/TimeTrackingReportResponse.cs` — EMPTY placeholder
- `Modules/Reports/Services/IProductivityReportService.cs` — EMPTY placeholder
- `Modules/Reports/Services/IProjectProgressService.cs` — EMPTY placeholder
- `Modules/Reports/Services/IReportsService.cs` — EMPTY placeholder
- `Modules/Reports/Services/ITeamWorkloadService.cs` — EMPTY placeholder
- `Modules/Reports/Services/ITimeReportService.cs` — EMPTY placeholder
- `Modules/Reports/Services/ProductivityReportService.cs` — EMPTY placeholder
- `Modules/Reports/Services/ProjectProgressService.cs` — EMPTY placeholder
- `Modules/Reports/Services/ReportsService.cs` — EMPTY placeholder
- `Modules/Reports/Services/TeamWorkloadService.cs` — EMPTY placeholder
- `Modules/Reports/Services/TimeReportService.cs` — EMPTY placeholder

## Definition of Done
Controller + request/response DTOs + service + entity/config + authorization + validation + migration (if relevant) + OpenAPI + tests + frontend smoke test; no silent mock substitutions.
