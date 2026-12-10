# TaskFlow — Backend Documentation (وثائق الباك إند)

**Source baseline:** project archive `TaskFlow_Full_Original_Project_With_Complete_Backend_Structure.zip`, inspected 2026-12-06. **Audience:** the five-person TaskFlow team. **Status:** design + implementation specification, NOT a claim that every feature is built.

## Purpose
This folder can be copied verbatim into `TaskFlow/docs/backend/`. It is designed to sit alongside existing frontend docs without replacing source code. It specifies what the ASP.NET Core .NET 10 backend must implement, why, who owns it, and how to verify it. All routes/table names introduced here are **proposed contracts** until the team implements and freezes them.

## Read in this order
1. `01-SYSTEM-OVERVIEW.md` — goals, modules, scope.
2. `02-ARCHITECTURE.md` — code structure and module boundaries.
3. `03-SETUP-AND-ENVIRONMENT.md` — running locally, DB, migration workflow.
4. `04-DATABASE-ERD-AND-SCHEMA.md` — entities, keys, relationship constraints.
5. `05-API-CONVENTIONS.md` then `06-API-ENDPOINT-CATALOG.md`.
6. `07-AUTHENTICATION-AND-SESSIONS.md` and `08-AUTHORIZATION-SECURITY.md`.
7. `modules/` — per-owner specs for all functional areas.
8. `09-VALIDATION-ERRORS-AND-OBSERVABILITY.md`, `10-TEST-PLAN.md`, `11-INTEGRATION-WORKFLOWS.md`.
9. `12-TEAM-OWNERSHIP-AND-SPRINT.md`, `13-DEPLOYMENT-AND-OPERATIONS.md`, `14-ACCEPTANCE-CHECKLIST.md`.
10. `15-FRONTEND-TO-BACKEND-MAP.md` and `16-SOURCE-STATUS-AUDIT.md` for traceability.

## Explicit source and truth rules
- `Program.cs`, `Data/TaskFlowDbContext.cs`, Identity user, and initial migrations are present in the supplied source. They do not prove the feature modules are implemented.
- Hundreds of `.cs` files in the uploaded expanded scaffold are zero-byte placeholders; a filename is NOT a working endpoint.
- Visual screen prompt files describe intended UI, not verified HTML / JS integration behavior.
- No build, integration tests, live email sending, file storage, production deployment or security audit was executed as part of writing these documents.
- Changes in API shape must be reflected in these docs and the frontend API client in the same PR.

## Team
Mostafa: foundation/auth/users/notifications/search/public/dashboard; Ahmed: workspaces/projects; Alaa: tasks/kanban; Ahd: time/calendar/gantt/reports; Eman: clients/deliverables/client portal.
