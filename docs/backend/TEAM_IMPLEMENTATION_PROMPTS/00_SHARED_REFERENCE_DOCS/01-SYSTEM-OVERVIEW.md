# 01 — System Overview & Scope

## Product
TaskFlow is a workspace-centered collaboration tool for freelancers and small teams. Internal users plan projects and tasks, track time, and produce reports. Clients see only specifically shared project information and published deliverables. Browser frontend: HTML5, CSS3, Vanilla JavaScript. Backend: ASP.NET Core Web API (.NET 10), C#, EF Core, SQL Server, ASP.NET Core Identity.

## System boundaries
- **Identity & accounts:** account creation, email confirmation, login/logout, password reset, profile and preferences.
- **Workspace collaboration:** workspace ownership, contextual roles, invites, members, settings.
- **Projects & task execution:** projects, access scopes, kanban, tasks, checklists, comments, activity, attachments.
- **Time and analytics:** timers, manual entries, timesheets, calendar, gantt, aggregate reports.
- **Client delivery:** clients, project sharing, versioned deliverables, reviews, approvals and change requests.
- **Cross-cutting:** notifications, search, public content, dashboard.

## MVP vs extensions
**Priority P0:** authenticated account, workspace + membership, project, task/board movement, time entry, client project sharing, published deliverable review, critical permission checks, persistence, frontend wiring. 
**Priority P1:** invite-email delivery, comments/checklists, task attachments, timer start/stop, basic reports, calendar. 
**Priority P2:** live notifications/SignalR, complex Gantt dependencies, templates, complex version diff, external OAuth, advanced exports, advanced analytics.

## Quality bar
Every list must scope to the current user/authorized workspace; every write requires resource permission; all dates stored as UTC instants where appropriate; client-facing data comes from explicit allowlists, not generic internal DTOs. No features should be presented as done before automated/manual end-to-end verification.
