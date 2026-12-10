# TaskFlow — GLOBAL BACKEND IMPLEMENTATION RULES (MANDATORY)

## Source of truth
Read `00_SHARED_REFERENCE_DOCS/00-START-HERE.md`, architecture, API conventions, schema, source status audit and the specific owner module spec BEFORE editing files. This package is a spec and prompt workflow, not proof of implemented backend. Existing real project files take precedence over placeholder suggestions; inspect actual source, migrations, current dependencies and frontend API calls. Proposed route names are not implementation evidence.

## Technical constraints
ASP.NET Core Web API / .NET 10 / C# / EF Core 10 / SQL Server / ASP.NET Core Identity, single modular monolith `TaskFlow.Api`, single `TaskFlowDbContext`, `Guid` identity type, `/api/v1` versioned API. Application code is asynchronous and cancellation-aware. Frontend remains HTML/CSS/Vanilla JS.

Respect shared contracts: `ApiResponse<T>`, `ApiError`, `PagedResult<T>`, `GlobalExceptionMiddleware`, `Permissions`, `PermissionService`, `ICurrentUserService`, `IEmailService`, and `IFileStorageService`. Do not silently rewrite or duplicate them.

## Mandatory security
- Derive identity/current-user data from authenticated Claims/Identity only; never trust role, UserId, or WorkspaceId supplied by a payload.
- Enforce server-side resource-level membership and permissions with consistent 401/403/404 behavior.
- Protect against IDOR, tenant data leaks, mass assignment, user enumeration, CSRF when browser cookies are used, insecure file upload/path traversal, email token replay, brute force, and secret leakage.
- Client Portal visibility is explicit and distinct from internal WorkspaceMember roles. Restrict each client to explicitly granted projects and published deliverables only.
- Validate strings, enums, dates, IDs, paging bounds, and access. Avoid unbounded queries and unsafe raw SQL. Return safe errors without stack traces, token plaintext, or personal data.

## Architectural consistency
Controllers handle input, authorization boundaries, and HTTP status codes. DTOs are separate from EF entities. Business logic belongs in services. EF constraints/configurations and migrations must be coordinated with the project lead. Use indexes/unique constraints for invariants and transactions for multi-entity writes. Preserve teammate ownership boundaries; never rewrite another owner's entities without agreement. Persist timestamps in UTC.

## Each implementation stage must include
1. Repository inspection and implementation status; exact files to create/modify; dependencies and missing information.
2. Complete actual C# code, required package commands, and incremental DI registrations. No pseudo-code or TODOs presented as complete features.
3. Request/response JSON examples, exact routes/status codes, and authentication/authorization rules.
4. EF configurations, keys/FKs/unique indexes/transactions only when needed; never create a competing DbContext or conflicting migrations.
5. Validation and error behavior, automated positive/negative/unauthorized/cross-tenant/edge tests, and reproducible commands.
6. UI integration notes for fetch, credentials/CSRF as configured, loading/error/empty states, and existing labels.
7. Actual build/test results only; list known limitations and remaining dependencies.

## Fast MVP priority
P0: Auth, workspace/project CRUD+permissions, task CRUD/Kanban, time entries/basic timer+report summaries, client CRUD+explicit grants+deliverables review. P1: invitations, checklists/comments, calendar, timesheets, delivery versions. P2: advanced Gantt dependencies/templates/exports/analytics. Never weaken security to meet a deadline.
