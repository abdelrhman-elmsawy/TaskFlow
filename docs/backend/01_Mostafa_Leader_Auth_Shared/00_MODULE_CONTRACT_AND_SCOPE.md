# مصطفى — قائد الفريق / Identity وShared Backend — Module master contract

## Ownership
Authentication, onboarding, account/security/preferences, notification inbox, global search, dashboard overview, public content, infrastructure and integration.
Modules: Auth, Users, Notifications, Search, Dashboard, Public

## Canonical entities
- `ApplicationUser (existing)`
- `UserPreference`
- `UserSession (only if session design requires)`
- `Notification`
- `ContactSubmission`
- `SearchReadModel (not necessarily a table)`

## Suggested API endpoints (proposed, inspect current source and frontend before freezing)
- `POST /api/v1/auth/register`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/logout`
- `POST /api/v1/auth/verify-email`
- `POST /api/v1/auth/forgot-password`
- `POST /api/v1/auth/reset-password`
- `GET /api/v1/users/me`
- `PATCH /api/v1/users/me`
- `GET /api/v1/notifications`
- `PATCH /api/v1/notifications/{id}/read`
- `GET /api/v1/search`
- `GET /api/v1/dashboard/overview`

## Cross-team dependencies
- Ahmed supplies Workspace membership and workspace filters
- Alaa supplies user task search/project task counts
- Ahd supplies time statistics and report reads
- Eman supplies authorized client-visible summaries

## Critical hard constraints
- Resource-level authorization: authenticated user may only see/change their own account; 2FA/email changes require revalidation; dashboard/search must filter membership.
- Edge cases: password reset non-enumeration; unverified email; expired token; concurrent sessions; account deletion and privacy export.
- Cross-check frontend screens: Auth forms, profile/preferences/security, notification inbox, dashboard and search.
- Single `TaskFlowDbContext`/Identity/Guid; no competing tables for cross-owner entities.
- No `TODO` pretending to be a finished API. Provide tests and actual running instructions.

## How to invoke each prompt
Attach this file + `00_GLOBAL_RULES_AND_CONTRACTS.md` + current relevant project source and module spec. Run prompts sequentially from `01_MODULE_EXECUTION_PROMPTS`, then screen acceptance prompts from `02_SCREEN_BY_SCREEN_PROMPTS`.
