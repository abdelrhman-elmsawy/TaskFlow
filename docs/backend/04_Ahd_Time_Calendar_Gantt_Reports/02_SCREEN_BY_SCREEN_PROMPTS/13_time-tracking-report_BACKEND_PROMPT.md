# Frontend-to-Backend implementation prompt — time-tracking-report

**Owner:** عهد عمار — Time Tracking وCalendar وGantt وReports  
**Reference frontend file:** `Ahd_TaskFlow_Frontend_Package/01-UI-Design-Prompts/13-time-tracking-report-UI-README.md`  
**Screen:** `time-tracking-report`  
**Status:** requirements mapping / proposed API — not proof of working frontend code.

## Prompt to copy
Act as the module owner for **TaskFlow ASP.NET Core .NET 10**. I need to make the **time-tracking-report** frontend screen fully functional against SQL Server. First inspect the real HTML/CSS/Vanilla JS for this exact screen plus related API client, then inspect server `.cs` files and DTOs; align names to the existing source instead of inventing a parallel application.

### Actual frontend design-reference excerpt (source ZIP)
> This is a design/prompt reference, not a verified HTML implementation. Confirm form fields and interactions against real frontend code.

```text
# UI DESIGN PROMPT 13 — Time Tracking Report
> **Copy/paste this whole prompt into an image/UI design tool.** Attach the TaskFlow official logo/brand board, already-approved TaskFlow app shell screenshot, and the relevant latest UI screenshots. This is a **single-screen high-fidelity image request**, not code. Ahmed/Alaa/Mostafa modules are context, not designs to reinvent.
## 01. Role and deliverable
Act as an award-winning Senior Product Designer, Creative Director, UX Information Architect, and Data Visualization Specialist. Design a **production-realistic, premium, pixel-accurate desktop TaskFlow UI mockup** for the **Time Tracking Report** interface. Its purpose: **Analyze recorded work hours by date, project, user, and billable classification.**.
Deliver **one** 1920×1080 landscape image. Include the complete page within the frame, with clear professional typography, crisp line icons, no clipping and legible mock data. Your design will be recreated as actual HTML/CSS/JavaScript later. It must look like one integrated application, not a generic template or a Figma component dump.
## 02. Brand and existing application shell
- Sage Green `#4CAF7B`; Olive `#2E7D32`; Warm Beige `#F5EFE6`; Terracotta `#C96F4A`.
- Charcoal `#1F2937`; Slate `#64748B`; Off-white `#FCFAF6`; Forest `#123B31`; Dark Forest `#0D2C26`.
- Font: **Inter**; use the real supplied TaskFlow logo (never redraw or rename it).
- Premium calm SaaS visual language: deep-green sidebar, creamy canvas, precise modular surfaces, soft borders/shadows, generous breathing space, restrained rounded corners, consistent SVG line icons. **NO EMOJIS**.
- Shared app shell belongs to **Mostafa**: sidebar/topbar/mobile-nav, form controls, modal/drawer/toast patterns. Ahd must reuse and extend, never duplicate their global foundations.
Use the approved TaskFlow structure: dark forest-green left app sidebar, warm off-white workspace surface, topbar with workspace switcher/search/notifications/avatar, subtle breadcrumb, and a functional-looking content region. Highlight the appropriate active nav item: **Reports**. Use authentic TaskFlow content density: professional, restrained, modern, with meaningful empty space.
## 03. UI layout blueprint for THIS page
Compose the screen with this **exact page-specific content hierarchy** and no unrelated dashboard widgets:
- Date-range filters and optional team member filter
- Total tracked hours, billable hours, non-billable hours KPI cards
- Daily hours line/bar trend
- Hours by project breakdown
- Detailed entries summary table
- CSV export affordance and empty state
```

### Candidate API routes for this screen
- `GET /api/v1/timer/active`
- `POST /api/v1/timer/start`
- `POST /api/v1/timer/pause`
- `POST /api/v1/timer/resume`
- `POST /api/v1/timer/stop`
- `GET /api/v1/time-entries`
- `POST /api/v1/time-entries`
- `GET /api/v1/timesheets`
- `GET /api/v1/reports/overview`

### Required analysis before code
1. Inventory all controls and interactions on the `time-tracking-report` screen: initial loads, submit/cancel, edit/delete/archive, search/filter/sort, pagination, modal confirmations, loading/empty/no-results/errors, profile/account state, and responsive interactions (only where present).
2. Make a **UI action → method/path → request DTO → response DTO → permission → status/error** table. If a screen is read-only, explicitly document that; do not invent endpoints to fill a table.
3. Identify relevant entity relationships, filtering and projection needs, select only authorized rows. Reuse shared `ApiResponse<T>` / `PagedResult<T>` conventions and current authentication scheme.
4. Implement missing backend endpoints/services/DTOs/EF configurations in the owning module; the backend receives IDs but verifies access to real workspace/project/client context; avoid cross-tenant IDOR.
5. Add validation for every editable field, database uniqueness and concurrency, safe enum/date/size bounds, and clear 400/401/403/404/409 handling. For account-sensitive screen, apply appropriate confirmation and CSRF policy; for file screen apply upload security.
6. Provide actual `fetch()` integration examples for the Vanilla JS screen including auth cookie credential semantics and CSRF as configured (never disable CSRF or expose secrets in localStorage). Include loading, retry, rollback optimistic UI changes, empty list and form validation UX.
7. Write tests for happy path, invalid form, unauthorized user, role restrictions, foreign workspace/project/client IDs, bad pagination, concurrency, and stage-specific edge cases: duplicate active timer, pause/resume race, cross-midnight, DST, Gantt cycles, zero denominators.
8. Deliver file-by-file C# implementation, exact API contract, EF migration instructions if required, runnable tests and a **screen acceptance checklist** listing what can now be demonstrated and what remains a placeholder. Report actual test evidence, not invented results.

### Boundary notes
- time data owner scope and manager permissions; reports never leak users across workspaces.
- Team contracts: Mostafa provides UserId and auth scope; Ahmed provides workspace/project membership and project date windows; Alaa provides TaskItem IDs, due/status/assignee data; Eman needs published project milestones only on client portal.
- Source screens describe intended UI. If current HTML lacks a control referenced here, state this discrepancy instead of altering design without approval.
