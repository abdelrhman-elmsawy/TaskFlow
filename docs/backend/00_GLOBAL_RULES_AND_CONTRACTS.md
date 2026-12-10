# TaskFlow — GLOBAL BACKEND IMPLEMENTATION RULES (MANDATORY)

## Source of truth
Read `00_SHARED_REFERENCE_DOCS/00-START-HERE.md`, architecture, API conventions, schema, source status audit and the specific owner module spec BEFORE editing files. This package is a spec and prompt workflow, not proof of implemented backend. Existing real project files take precedence over placeholder suggestions; inspect actual source, migrations, current dependencies and frontend API calls. Proposed route names are not implementation evidence.

## Technical constraints
ASP.NET Core Web API / .NET 10 / C# / EF Core 10 / SQL Server / ASP.NET Core Identity, single modular monolith `TaskFlow.Api`, single `TaskFlowDbContext`, `Guid` identity type, versioned API prefix `/api/v1`, async cancellation-aware application code. Frontend remains HTML/CSS/Vanilla JS. Respect existing `ApiResponse<T>`, `ApiError`, `PagedResult<T>`, `GlobalExceptionMiddleware`, `Permissions`, `PermissionService`, `ICurrentUserService`, `IEmailService`, `IFileStorageService`; do not silently rewrite or duplicate these contracts.

## Mandatory security
- Identity/current-user data comes from authenticated Claims/Identity only; NEVER trust role, UserId, WorkspaceId authorization from payload alone. Ensure server-side resource-level membership and permissions with 401/403/404 consistency.
- Protect against IDOR, tenant data leaks, mass assignment, user enumeration, CSRF when using browser cookies, insecure file upload/path traversal, email token replay, brute force and secret leakage.
- ClientPortal visibility is explicit and distinct from internal WorkspaceMember roles; restrict each client to granted projects/published deliverables.
- Validate all strings/enums/dates/IDs, paging bounds and access; no raw SQL strings or unbounded queries. Return safe errors and avoid leaking stack traces, token plaintext and personal data.

## Architectural consistency
Controllers = input + authorization + status codes; DTOs separate from EF entities; business logic in Services; EF constraints/configurations and migrations coordinated with leader. Use indexes/unique constraints for invariants and transactions for multi-entity writes. Keep project ownership boundaries; never rewrite other teammate's entities without agreeing on public contracts. Normalize UTC timestamps + documented display timezone conversion. Do not promise features that have only placeholders.

## Each prompt delivery requirements
1. Begin with repo inspection and confirm current implementation status; list files you will create/modify; identify dependencies and missing information.
2. Produce COMPLETE actual C# code for relevant files only, necessary NuGet commands and DI registration. No pseudo-code or TODO that disguises incomplete features.
3. Include request/response JSON examples, exact routes/status codes and authentication/authorization rules.
4. Include EF Core entity configurations, keys/FKs/unique indexes/transactions only when the task demands; do not independently create competing DbContexts or conflicting migrations.
5. Include validation and error behavior, automated tests (positive/negative/unauthorized/cross-tenant/edge) and reproducible commands.
6. Provide UI integration notes: correct `fetch`, credentials/CSRF as configured, loading/error/empty behavior, preserve existing page labels.
7. End with checklist: build (actual, not claimed), tests (actual, not claimed), frontend contract, files changed, known limitations and follow-up prompt.

## Fast 6-day MVP priority
P0: Auth, workspace/project CRUD+permissions, task CRUD/Kanban, time entries/basic timer+report summaries, client CRUD+explicit grants+deliverables review; P1: invitations, checklists/comments, calendar, timesheets, delivery versions; P2: advanced Gantt dependencies/templates/exports/analytics. Never circumvent security for deadline; simplify feature surface instead.
