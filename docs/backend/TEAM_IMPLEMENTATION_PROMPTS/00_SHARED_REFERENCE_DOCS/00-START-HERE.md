# TaskFlow — Backend Documentation

**Status:** implementation specification, not proof that features are built. Routes and table names are proposed until implemented and frozen. The source baseline for these notes is the supplied TaskFlow project archive inspected on 2026-12-06; this repository was empty when initialized on 2026-12-10.

## Read in this order
1. `01-SYSTEM-OVERVIEW.md` — product goals and modules.
2. `02-ARCHITECTURE.md` — code structure and module boundaries.
3. `03-SETUP-AND-ENVIRONMENT.md` — local setup, database, migrations.
4. `04-DATABASE-ERD-AND-SCHEMA.md` — entities and relationships.
5. `05-API-CONVENTIONS.md` and `06-API-ENDPOINT-CATALOG.md`.
6. `07-AUTHENTICATION-AND-SESSIONS.md` and `08-AUTHORIZATION-SECURITY.md`.
7. `modules/` — each owner's module specification.
8. `09-VALIDATION-ERRORS-AND-OBSERVABILITY.md`, `10-TEST-PLAN.md`, `11-INTEGRATION-WORKFLOWS.md`.
9. `12-TEAM-OWNERSHIP-AND-SPRINT.md`, `13-DEPLOYMENT-AND-OPERATIONS.md`, `14-ACCEPTANCE-CHECKLIST.md`.
10. `15-FRONTEND-TO-BACKEND-MAP.md` and `16-SOURCE-STATUS-AUDIT.md`.

## Source and truth rules
- The supplied project archive reportedly contains `Program.cs`, `Data/TaskFlowDbContext.cs`, Identity user, and initial migrations. That does not prove that feature modules are implemented.
- Hundreds of `.cs` files in the supplied expanded scaffold are reported as zero-byte placeholders; a filename is not a working endpoint.
- Screen prompt files describe intended UI, not verified frontend API integration.
- The documentation author did not run a build, integration tests, live email, file storage, deployment, or a security audit.
- This newly created GitHub repository started empty; inspect and port the actual source foundation before implementing features. Do not invent a replacement Identity/DbContext and do not claim a successful build unless one is actually run.

## Team ownership
- Mostafa: foundation, authentication, users, notifications, search, public and dashboard services.
- Ahmed: workspaces and projects.
- Alaa: tasks and Kanban.
- Ahd: time tracking, calendar, Gantt, reports.
- Eman: clients, deliverables, client portal.
