# Frontend-to-Backend implementation prompt — project-overview

**Owner:** أحمد رضا — Workspaces وProjects  
**Reference frontend file:** `Ahmed_TaskFlow_Frontend_Package/01-UI-Design-Prompts/09-project-overview-UI-README.md`  
**Screen:** `project-overview`  
**Status:** requirements mapping / proposed API — not proof of working frontend code.

## Prompt to copy
Act as the module owner for **TaskFlow ASP.NET Core .NET 10**. I need to make the **project-overview** frontend screen fully functional against SQL Server. First inspect the real HTML/CSS/Vanilla JS for this exact screen plus related API client, then inspect server `.cs` files and DTOs; align names to the existing source instead of inventing a parallel application.

### Actual frontend design-reference excerpt (source ZIP)
> This is a design/prompt reference, not a verified HTML implementation. Confirm form fields and interactions against real frontend code.

```text
# TaskFlow — UI DESIGN PROMPT 09/14
**Screen:** Project Overview
**Owner:** Ahmed Reda Ahmed Sedik — Workspaces & Projects
**Screen path after implementation:** `frontend/pages/app/projects/overview.html`
**Deliverable now:** One complete **static image** of this page, NOT HTML/CSS/JS.
## Your role and exact goal
Act as a top-tier SaaS Creative Director, Principal Product Designer, visual interaction designer and Figma-level art director. Design the **Project Overview** page for TaskFlow to a premium, meticulously aligned, polished enterprise SaaS standard. TaskFlow serves individuals, freelancers, teams and companies with workspaces, projects, tasks, schedules, time tracking and a separate Client Portal.
**What this page does:** لوحة تفاصيل مشروع واحد: وصفه وأعضاؤه ومراحل تقدمه وروابط النواحي المتخصصة.
Your task is specifically THIS page; do not generate the other 13 pages or drift into another team's feature.
## Brand palette and core aesthetic
- Dark Forest: `#0D2C26` (sidebar/brand depth)
- Forest: `#123B31` (headings, deep surfaces)
- Olive: `#2E7D32` (primary actions)
- Sage: `#4CAF7B` (focus/selection/success)
- Warm Beige: `#F5EFE6` (background)
- Off-white: `#FCFAF6` (surfaces)
- Terracotta: `#C96F4A` (restrained highlights)
- Charcoal: `#1F2937` (main text)
- Slate: `#64748B` (muted text)
- Font: **Inter**; line icons SVG, no emoji anywhere in UI.
## Exact visual and art-direction rules
- Receive and inspect the official **TaskFlow brand board**, original logo asset, Ahmed-related approved screenshots if supplied, and the existing Public/Auth/Onboarding UI. The latest brand image is a reference, not a license to redraw the logo; use the real logo asset. **No emojis in any interface**.
- Produce **one complete 16:9, high-resolution desktop UI mockup** for this exact screen, with no side-by-side unrelated concepts, no collage and no code. The mockup must look like a real running SaaS page with precisely aligned UI, readable labels, realistic content and purposeful actions.
- Maintain the shared App Shell: a restrained deep-forest sidebar (~248–260px at desktop) with official brand logo, workspace switcher and navigation (Overview, Projects, Tasks, Calendar, Time Tracking, Team, Clients where applicable, Reports, Settings); off-white topbar (~68–76px) with workspace context, search, notifications and user menu. On this page, show the correct active nav item. The public floating glass Navbar belongs to the marketing website, **not** the internal App Shell.
- Canvas: warm off-white/beige, subtle organic curves only where the references use them, gen
```

### Candidate API routes for this screen
- `GET /api/v1/workspaces`
- `POST /api/v1/workspaces`
- `PATCH /api/v1/workspaces/{id}`
- `GET /api/v1/workspaces/{id}/members`
- `POST /api/v1/workspaces/{id}/invitations`
- `GET /api/v1/workspaces/{id}/projects`
- `POST /api/v1/workspaces/{id}/projects`
- `GET /api/v1/projects/{id}`
- `PATCH /api/v1/projects/{id}`
- `POST /api/v1/projects/{id}/archive`
- `POST /api/v1/projects/{id}/restore`

### Required analysis before code
1. Inventory all controls and interactions on the `project-overview` screen: initial loads, submit/cancel, edit/delete/archive, search/filter/sort, pagination, modal confirmations, loading/empty/no-results/errors, profile/account state, and responsive interactions (only where present).
2. Make a **UI action → method/path → request DTO → response DTO → permission → status/error** table. If a screen is read-only, explicitly document that; do not invent endpoints to fill a table.
3. Identify relevant entity relationships, filtering and projection needs, select only authorized rows. Reuse shared `ApiResponse<T>` / `PagedResult<T>` conventions and current authentication scheme.
4. Implement missing backend endpoints/services/DTOs/EF configurations in the owning module; the backend receives IDs but verifies access to real workspace/project/client context; avoid cross-tenant IDOR.
5. Add validation for every editable field, database uniqueness and concurrency, safe enum/date/size bounds, and clear 400/401/403/404/409 handling. For account-sensitive screen, apply appropriate confirmation and CSRF policy; for file screen apply upload security.
6. Provide actual `fetch()` integration examples for the Vanilla JS screen including auth cookie credential semantics and CSRF as configured (never disable CSRF or expose secrets in localStorage). Include loading, retry, rollback optimistic UI changes, empty list and form validation UX.
7. Write tests for happy path, invalid form, unauthorized user, role restrictions, foreign workspace/project/client IDs, bad pagination, concurrency, and stage-specific edge cases: duplicate invite, expired token, archived project, role escalation, cross-tenant lookups.
8. Deliver file-by-file C# implementation, exact API contract, EF migration instructions if required, runnable tests and a **screen acceptance checklist** listing what can now be demonstrated and what remains a placeholder. Report actual test evidence, not invented results.

### Boundary notes
- owner/admin/member/viewer is contextual, last owner cannot be removed; project members subset of workspace members.
- Team contracts: Mostafa owns Identity/current user and global authorization interfaces; Alaa consumes ProjectId and valid project access; Ahd consumes Workspace/Project scoped aggregations; Eman consumes project grants for clients.
- Source screens describe intended UI. If current HTML lacks a control referenced here, state this discrepancy instead of altering design without approval.
