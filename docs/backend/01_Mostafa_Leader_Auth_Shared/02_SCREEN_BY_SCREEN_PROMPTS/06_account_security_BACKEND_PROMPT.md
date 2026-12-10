# Frontend-to-Backend implementation prompt — account_security

**Owner:** مصطفى — قائد الفريق / Identity وShared Backend  
**Reference frontend file:** `TaskFlow_Mostafa_Dashboard_Prompts/01_MOSTAFA_DASHBOARD/06_account_security/FRONTEND_IMPLEMENTATION_PROMPT.md`  
**Screen:** `account_security`  
**Status:** requirements mapping / proposed API — not proof of working frontend code.

## Prompt to copy
Act as the module owner for **TaskFlow ASP.NET Core .NET 10**. I need to make the **account_security** frontend screen fully functional against SQL Server. First inspect the real HTML/CSS/Vanilla JS for this exact screen plus related API client, then inspect server `.cs` files and DTOs; align names to the existing source instead of inventing a parallel application.

### Actual frontend design-reference excerpt (source ZIP)
> This is a design/prompt reference, not a verified HTML implementation. Confirm form fields and interactions against real frontend code.

```text
# TASKFLOW — ULTIMATE FRONTEND IMPLEMENTATION MASTER PROMPT
## Security Settings | 01 Mostafa Shared Dashboard
### Implement in EXISTING TaskFlow repository — HTML5 + CSS3 + Vanilla JavaScript ES6+
## 01. ROLE, PURPOSE AND EXECUTION CONTRACT
Act as Principal Vanilla-JavaScript Frontend Engineer, UI Implementation Lead, Design-System Integrator, Accessibility Specialist and QA Engineer. You are not creating a new application. Implement the approved **Security Settings** screenshot pixel-accurately within the current TaskFlow frontend while connecting to shared canonical demo services. Goal: **Present account protection controls and current-session overview**. Supply actual source files, working interactions, tests and a truthful completion report; do not merely describe code or paste static HTML.
# SHARED IMPLEMENTATION CONTRACT — MUST FOLLOW
1. Existing repository FIRST. Inspect actual frontend/ tree, actual imports/exports, services, route maps, test tooling, seeded stores and asset paths. All example file paths in prompts are suggested, NOT confirmed. Do not create duplicate services/components or reset project.
2. Stack: HTML5, CSS3, Vanilla JavaScript ES6+ native modules; no React/Vue/Angular/TypeScript/Bootstrap/Tailwind/jQuery or unapproved dependencies. Use semantic HTML, keyboard focus, explicit labels, touch targets >=44px, reduced motion, accessible announcements.
3. Shared CSS: foundation/tokens.css, foundation/base.css, layouts/app-shell.css, components/{buttons,forms,modals,badges,feedback}.css and page-specific CSS. Use actual codebase naming conventions. Shared app shell is owned by Mostafa.
4. Shared JS: core/{paths,navigation,storage}, services/mock/{auth,workspace,project,task,client,time,invitation,notification}, UI components and state selectors. Discover actual modules; don't invent imports as if they exist. Use one canonical store per domain; seed demo fixtures only once with stable IDs.
5. Ownership: Mostafa auth, account, shell, shared UI and integration; Ahmed workspaces/projects/membership; Alaa tasks/Kanban/checklists/comments/attachments; Ahd time/calendar/Gantt/reports; Eman clients/client portal/deliverables/reviews. Coordinate via module contracts, never parallel stores.
6. Roles: Owner/Admin/Member/Viewer internal workspace roles; project membership also matters. Client != internal workspace member. Client Portal renders ONLY explicitly shared and authorized data and uses its own shell. Frontend-only mock permissions are NOT production security; server must verify real auth and scope.
7. No unsupported features: no fake re
```

### Candidate API routes for this screen
- `POST /api/v1/auth/register`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/logout`
- `POST /api/v1/auth/verify-email`
- `POST /api/v1/auth/forgot-password`
- `POST /api/v1/auth/reset-password`
- `GET /api/v1/users/me`
- `PATCH /api/v1/users/me`

### Required analysis before code
1. Inventory all controls and interactions on the `account_security` screen: initial loads, submit/cancel, edit/delete/archive, search/filter/sort, pagination, modal confirmations, loading/empty/no-results/errors, profile/account state, and responsive interactions (only where present).
2. Make a **UI action → method/path → request DTO → response DTO → permission → status/error** table. If a screen is read-only, explicitly document that; do not invent endpoints to fill a table.
3. Identify relevant entity relationships, filtering and projection needs, select only authorized rows. Reuse shared `ApiResponse<T>` / `PagedResult<T>` conventions and current authentication scheme.
4. Implement missing backend endpoints/services/DTOs/EF configurations in the owning module; the backend receives IDs but verifies access to real workspace/project/client context; avoid cross-tenant IDOR.
5. Add validation for every editable field, database uniqueness and concurrency, safe enum/date/size bounds, and clear 400/401/403/404/409 handling. For account-sensitive screen, apply appropriate confirmation and CSRF policy; for file screen apply upload security.
6. Provide actual `fetch()` integration examples for the Vanilla JS screen including auth cookie credential semantics and CSRF as configured (never disable CSRF or expose secrets in localStorage). Include loading, retry, rollback optimistic UI changes, empty list and form validation UX.
7. Write tests for happy path, invalid form, unauthorized user, role restrictions, foreign workspace/project/client IDs, bad pagination, concurrency, and stage-specific edge cases: password reset non-enumeration; unverified email; expired token; concurrent sessions; account deletion and privacy export.
8. Deliver file-by-file C# implementation, exact API contract, EF migration instructions if required, runnable tests and a **screen acceptance checklist** listing what can now be demonstrated and what remains a placeholder. Report actual test evidence, not invented results.

### Boundary notes
- authenticated user may only see/change their own account; 2FA/email changes require revalidation; dashboard/search must filter membership.
- Team contracts: Ahmed supplies Workspace membership and workspace filters; Alaa supplies user task search/project task counts; Ahd supplies time statistics and report reads; Eman supplies authorized client-visible summaries.
- Source screens describe intended UI. If current HTML lacks a control referenced here, state this discrepancy instead of altering design without approval.
