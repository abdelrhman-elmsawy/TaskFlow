# Prompt 02/12 — Authentication threat model & session strategy

**Owner:** مصطفى — قائد الفريق / Identity وShared Backend  
**Modules:** Auth, Users, Notifications, Search, Dashboard, Public  
**Priority:** P0 / essential

## Copy-paste prompt — implement this stage
You are a senior ASP.NET Core .NET 10 backend engineer implementing the TaskFlow graduation app. **Do not begin changing files until you inspect the actual repository state.** Read `00_GLOBAL_RULES_AND_CONTRACTS.md`, `00_MODULE_CONTRACT_AND_SCOPE.md`, and relevant docs in `00_SHARED_REFERENCE_DOCS/`. If files are placeholders, say so. Do not silently overwrite an existing working implementation.

### Exactly this stage
**Authentication threat model & session strategy.**

Use current ASP.NET Core Identity with cookie authentication or explicitly approved token approach. Define CSRF handling for browser mutations, SameSite/Secure/HttpOnly, cross-origin credentials policy, anti-enumeration, account lockout, session revoke. Never store raw tokens, credentials or reset links in logs.

### Relevant architecture and data
- Modules you own: `Auth, Users, Notifications, Search, Dashboard, Public`. Do not introduce a separate Web API or DbContext.
- Main entities/references: ApplicationUser (existing), UserPreference, UserSession (only if session design requires), Notification, ContactSubmission, SearchReadModel (not necessarily a table).
- Important foreign ownership/contracts: Ahmed supplies Workspace membership and workspace filters; Alaa supplies user task search/project task counts; Ahd supplies time statistics and report reads; Eman supplies authorized client-visible summaries.
- Resource security for this stage: authenticated user may only see/change their own account; 2FA/email changes require revalidation; dashboard/search must filter membership.
- Required negative/edge cases: password reset non-enumeration; unverified email; expired token; concurrent sessions; account deletion and privacy export.

### Implementation procedure (strict)
1. Read actual current files from `TaskFlow.Api/Modules/` and `TaskFlow.Api/Data/`; identify exact target files and source dependencies. Ask no generic questions if repository evidence answers them. If a contract must be decided, state assumption and one alternative.
2. Produce a concise plan naming exact `.cs` files that will change. Preserve existing .NET 10, EF Core 10, Identity GUID, single DbContext, common response/error and versioned routes.
3. Write complete compile-ready code for this stage: entity/EF configuration only if needed, DTOs, validators, `I...Service` + implementation, thin controller, DI registrations (as incremental patches), and any scoped permission handler needed.
4. Validate IDs/inputs, tenant and user membership, roles, dates, enum values, max query limits, concurrency, uniqueness and side effects appropriate to this stage. Use UTC timestamps and cancellation tokens.
5. For each endpoint modified: show HTTP method/path, auth requirement, request JSON, successful response JSON, 400/401/403/404/409 cases, and paging rules if lists are returned.
6. Include reproducible manual test examples and automated tests for happy path, invalid fields, unauthenticated requests, unauthorized access to another workspace/project/client, and stage-specific edge cases.
7. End with exact file diff summary; `dotnet build` and test commands; migration impact + rollback notes; what is implemented vs still missing. Never fabricate tool execution results.

### Strong acceptance tests for this stage
- Do not create dependencies toward UI implementation classes; frontend contract is HTTP JSON only.
- Do not use claimed role from browser as access authority.
- All read/filter/search endpoints apply authorization **before** aggregate/list projection.
- State-changing operations enforce both authorization and ownership/relationship invariants.
- If required packages, auth policy, service contracts or migration are missing, include smallest safe incremental patch rather than rewriting project foundation.
- Stage implementation must be usable by the next prompt; no dead controller stubs.

### Output format
A. Audit & affected files → B. Exact implementation (full file-by-file code) → C. Registration/EF configuration → D. Endpoint reference examples → E. Security/validation decisions → F. Unit/integration tests → G. Run/verify steps → H. Known limitations and next stage.
