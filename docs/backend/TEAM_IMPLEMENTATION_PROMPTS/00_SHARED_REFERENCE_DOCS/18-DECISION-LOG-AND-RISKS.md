# 18 — Decisions, Open Questions & Risks

## Frozen for the current plan
- .NET 10 / ASP.NET Core Web API / EF Core 10 / SQL Server.
- Single API project, one DbContext, modular folder structure.
- Guid User ID and Domain entity IDs.
- Workspace-specific roles; independent Client Project Access.
- English UI/API field names, UTC timestamps, versioned `/api/v1` endpoints.

## Must decide together before implementation
1. Cookie same-origin versus cross-origin setup and CSRF token pattern.
2. Standard API error envelope vs ProblemDetails; exact field error contract.
3. Project visibility semantics (workspace-wide vs explicitly invited project members).
4. Which deliverable versions can be reviewed and whether review is immutable.
5. File storage provider and SMTP/demo sender implementation.
6. Timer accounting while paused and across server restarts.
7. Gantt dependency operations in MVP or P2.
8. Concrete frontend API base URL and deployment origin arrangement.

## Highest risks
- Empty scaffold files mistaken for completed features.
- Cross-tenant leakage caused by filtering only on resource ID.
- EF migration snapshot conflicts across five branches.
- Broken cross-module DTO names or status enums.
- Sending email synchronously and losing changes on SMTP failure.
- File attachments stored in publicly served directories.
- Late integration, no end-to-end demo before final day.

## Change log template
`Date | Decision | Owner | Reason | Impacted modules | Frontend changes | DB migration needed`.
