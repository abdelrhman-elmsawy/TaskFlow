# Prompt 01/12 — Map 15 time/calendar/report frontend screens

**Owner:** عهد عمار — Time Tracking وCalendar وGantt وReports  
**Modules:** TimeTracking, Calendar, Gantt, Reports  
**Priority:** P0 / essential

## Copy-paste prompt — implement this stage
You are a senior ASP.NET Core .NET 10 backend engineer implementing the TaskFlow graduation app. **Do not begin changing files until you inspect the actual repository state.** Read `00_GLOBAL_RULES_AND_CONTRACTS.md`, `00_MODULE_CONTRACT_AND_SCOPE.md`, and relevant docs in `00_SHARED_REFERENCE_DOCS/`. If files are placeholders, say so. Do not silently overwrite an existing working implementation.

### Exactly this stage
**Map 15 time/calendar/report frontend screens.**

Audit time dashboard, active timer, entries, manual, timesheets, calendar/create, Gantt, milestone/dependencies, five report screens. Identify date/time zone and filtering defaults.

### Relevant architecture and data
- Modules you own: `TimeTracking, Calendar, Gantt, Reports`. Do not introduce a separate Web API or DbContext.
- Main entities/references: TimeEntry, TimerSession, CalendarEvent, Milestone, TaskDependency, Report DTOs/aggregates (do not persist by default).
- Important foreign ownership/contracts: Mostafa provides UserId and auth scope; Ahmed provides workspace/project membership and project date windows; Alaa provides TaskItem IDs, due/status/assignee data; Eman needs published project milestones only on client portal.
- Resource security for this stage: time data owner scope and manager permissions; reports never leak users across workspaces.
- Required negative/edge cases: duplicate active timer, pause/resume race, cross-midnight, DST, Gantt cycles, zero denominators.

### Implementation procedure (strict)
1. Read actual current files from `TaskFlow.Api/Modules/` and `TaskFlow.Api/Data/`; identify exact target files and source dependencies. Ask no generic questions if repository evidence answers them. If a contract must be decided, state assumption and one alternative.
2. Produce a concise plan naming exact `.cs` files that will change. Preserve existing .NET 10, EF Core 10, Identity GUID, single DbContext, common response/error and versioned routes.
3. Write complete compile-ready code for this stage: entity/EF configuration only if needed, DTOs, validators, `I...Service` + implementation, thin controller, DI registrations (as incremental patches), and any scoped permission handler needed.
4. Validate IDs/inputs, tenant and user membership, roles, dates, enum values, max query limits, concurrency, uniqueness and side effects appropriate to this stage. Use UTC timestamps and cancellation tokens.
5. For each endpoint modified: show HTTP method/path, auth requirement, request JSON, successful response JSON, 400/401/403/404/409 cases, and paging rules if lists are returned.
6. Include reproducible manual test examples and automated tests for happy path, invalid fields, unauthenticated requests, unauthorized access to another workspace/project/client, and stage-specific edge cases.
7. End with exact file diff summary; `dotnet build` and test commands; migration impact + rollback notes; what is implemented vs still missing. Never fabricate tool execution results.

### Strong acceptance tests for this stage
- Do not create dependencies toward UI implementation classes; frontend contract is HTTP JSON only.
- Do not use claimed role from browser as access authority.
- All read/filter/search endpoints apply authorization **before** aggregate/list projection.
- State-changing operations enforce both authorization and ownership/relationship invariants.
- If required packages, auth policy, service contracts or migration are missing, include smallest safe incremental patch rather than rewriting project foundation.
- Stage implementation must be usable by the next prompt; no dead controller stubs.

### Output format
A. Audit & affected files → B. Exact implementation (full file-by-file code) → C. Registration/EF configuration → D. Endpoint reference examples → E. Security/validation decisions → F. Unit/integration tests → G. Run/verify steps → H. Known limitations and next stage.
