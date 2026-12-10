# Frontend-to-Backend implementation prompt — task-attachments

**Owner:** آلاء عصام — Tasks وKanban  
**Reference frontend file:** `Alaa_TaskFlow_Frontend_Package/01-UI-Design-Prompts/10-task-attachments-UI-README.md`  
**Screen:** `task-attachments`  
**Status:** requirements mapping / proposed API — not proof of working frontend code.

## Prompt to copy
Act as the module owner for **TaskFlow ASP.NET Core .NET 10**. I need to make the **task-attachments** frontend screen fully functional against SQL Server. First inspect the real HTML/CSS/Vanilla JS for this exact screen plus related API client, then inspect server `.cs` files and DTOs; align names to the existing source instead of inventing a parallel application.

### Actual frontend design-reference excerpt (source ZIP)
> This is a design/prompt reference, not a verified HTML implementation. Confirm form fields and interactions against real frontend code.

```text
# TaskFlow — UI DESIGN MASTER PROMPT 10/13
## Task Attachments | آلاء — Task Management & Kanban
> **Purpose:** Copy this entire Markdown prompt into your image/UI design tool, attach the **original TaskFlow logo and approved brand/application screenshots**, and request **one high-fidelity desktop UI mockup** for this exact view. This document requests a design image, not executable code.
## 1. Role and visual standard
Act as an internationally recognized Senior SaaS Product Designer and Creative Director. Create an original, exceptional, **production-realistic TaskFlow `Task Attachments` user-interface screenshot**, not a generic template, wireframe, or Figma placeholder. The visual must be highly legible, elegant, balanced, practical, and consistent with every other TaskFlow screen. Produce one complete landscape image at **1920×1080 (16:9)** or equivalent, showing no clipped controls. Treat this design as a handoff-ready visual specification for a pure HTML/CSS/vanilla JS engineer.
**Functional goal:** Organize and preview files attached to tasks using browser-only demo file handling.
**Place in product:** task detail tab with optional deep-link page. The design is a **task-detail tab/section first**. Produce a clear high-fidelity view of the tab within Task Details; a standalone route may be used for deep-linking, but do not duplicate the application shell unnecessarily.
## 2. Non-negotiable brand art direction
- **TaskFlow palette:** Sage `#4CAF7B`, Olive `#2E7D32`, Warm Beige `#F5EFE6`, Terracotta `#C96F4A`, Charcoal `#1F2937`, Slate `#64748B`, Off-white `#FCFAF6`, Forest `#123B31`, Dark Forest `#0D2C26`.
- **Typography:** Inter, high-contrast headings, polished 14–16px body text, consistent weights.
- **Shell:** reuse Mostafa’s dark forest-green App Sidebar, warm cream content canvas, Topbar, workspace switcher and responsive mobile navigation, never recreate an unrelated shell.
- **Interaction visuals:** soft radius (~12–16px controls, ~20–24px cards), sage focus rings, subtle borders/shadows, consistent SVG line icons, minimal animation, no emoji.
- **Source of truth:** the supplied original TaskFlow logo/brand board and approved public/auth/app UI screenshots; do not redraw or restyle the logo.
Use an intentional editorial layout, real task-management hierarchy, accurate domain terminology, balanced negative space, compact professional data density, and careful alignment. Preserve the app shell, spacing rhythm and icon family seen in the supplied TaskFlow references. No purple-dominant generic SaaS theme, no excess gradients, no huge empty card
```

### Candidate API routes for this screen
- `GET /api/v1/projects/{id}/tasks`
- `POST /api/v1/projects/{id}/tasks`
- `GET /api/v1/tasks/my`
- `PATCH /api/v1/tasks/{id}`
- `PATCH /api/v1/tasks/{id}/move`
- `POST /api/v1/tasks/{id}/comments`
- `POST /api/v1/tasks/{id}/attachments`
- `POST /api/v1/tasks/{id}/archive`

### Required analysis before code
1. Inventory all controls and interactions on the `task-attachments` screen: initial loads, submit/cancel, edit/delete/archive, search/filter/sort, pagination, modal confirmations, loading/empty/no-results/errors, profile/account state, and responsive interactions (only where present).
2. Make a **UI action → method/path → request DTO → response DTO → permission → status/error** table. If a screen is read-only, explicitly document that; do not invent endpoints to fill a table.
3. Identify relevant entity relationships, filtering and projection needs, select only authorized rows. Reuse shared `ApiResponse<T>` / `PagedResult<T>` conventions and current authentication scheme.
4. Implement missing backend endpoints/services/DTOs/EF configurations in the owning module; the backend receives IDs but verifies access to real workspace/project/client context; avoid cross-tenant IDOR.
5. Add validation for every editable field, database uniqueness and concurrency, safe enum/date/size bounds, and clear 400/401/403/404/409 handling. For account-sensitive screen, apply appropriate confirmation and CSRF policy; for file screen apply upload security.
6. Provide actual `fetch()` integration examples for the Vanilla JS screen including auth cookie credential semantics and CSRF as configured (never disable CSRF or expose secrets in localStorage). Include loading, retry, rollback optimistic UI changes, empty list and form validation UX.
7. Write tests for happy path, invalid form, unauthorized user, role restrictions, foreign workspace/project/client IDs, bad pagination, concurrency, and stage-specific edge cases: race on reorder, invalid assignee, archived task, comment author, unsafe binary.
8. Deliver file-by-file C# implementation, exact API contract, EF migration instructions if required, runnable tests and a **screen acceptance checklist** listing what can now be demonstrated and what remains a placeholder. Report actual test evidence, not invented results.

### Boundary notes
- validate current project access on EVERY task/column/comment/attachment query, including nested IDs.
- Team contracts: Ahmed owns WorkspaceId, ProjectId, membership and per-project access; Mostafa provides current user and file storage contract; Ahd consumes task status, dates and task identifiers for Gantt/time; Eman can reference project deliverables but cannot read private tasks from client portal.
- Source screens describe intended UI. If current HTML lacks a control referenced here, state this discrepancy instead of altering design without approval.
