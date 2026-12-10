# TaskFlow

Backend implementation workspace for the TaskFlow graduation project.

## Current status

This repository is the implementation workspace for the shared TaskFlow backend. The backend specification targets ASP.NET Core Web API on .NET 10, EF Core 10, SQL Server, ASP.NET Core Identity with GUID keys, and a single modular-monolith API / DbContext.

The first implementation scope assigned here is the Clients, Deliverables, and Client Portal modules. Work must integrate with the shared Identity, Workspace, and Project contracts; it must not create parallel authentication, database, or DbContext implementations.

## Source of truth

- `docs/backend/` — shared architecture, API, database, security, and acceptance documentation.
- `docs/backend/TEAM_IMPLEMENTATION_PROMPTS/` — ordered team prompts and module-specific implementation steps.
- `docs/implementation/eman/` — Eman's module-specific scope and execution checklist.

## Important

The documentation is a specification, not proof that the features have been implemented or tested. Build and test results will only be reported after they are actually run in an environment with the .NET SDK and required dependencies.
