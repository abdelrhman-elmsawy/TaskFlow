# Prompt 09/12 — Client portal read-model isolation

**Owner:** إيمان محمد — Clients وDeliverables وClient Portal  
**Modules:** Clients, Deliverables, ClientPortal  
**Priority:** P1 / review / integration

## Copy-paste prompt — implement this stage
You are a senior ASP.NET Core .NET 10 backend engineer implementing the TaskFlow graduation app. **Do not begin changing files until you inspect the actual repository state.** Read `00_GLOBAL_RULES_AND_CONTRACTS.md`, `00_MODULE_CONTRACT_AND_SCOPE.md`, and relevant docs in `00_SHARED_REFERENCE_DOCS/`. If files are placeholders, say so. Do not silently overwrite an existing working implementation.

### Exactly this stage
**Client portal read-model isolation.**

Client portal dashboard/project summaries/milestones/activity: only explicitly shared and published resources, positive permission checks, no internal task comments, private hours, staff details or unshared docs.

### Relevant architecture and data
- Modules you own: `Clients, Deliverables, ClientPortal`. Do not introduce a separate Web API or DbContext.
- Main entities/references: Client, ClientUser, ClientInvitation, ClientProjectAccess, Deliverable, DeliverableVersion, DeliverableReview, ChangeRequest, ClientActivityEvent.
- Important foreign ownership/contracts: Mostafa owns Identity, email delivery, file storage and client user login; Ahmed owns ProjectId, WorkspaceId and internal permission rules; Alaa provides tasks only via explicitly shared summary if approved; Ahd exposes client-facing milestones only when explicitly allowed.
- Resource security for this stage: public client portal cannot access internal tasks/notes or nonpublished versions; explicit project grants only.
- Required negative/edge cases: revoked grant, client A seeing B, concurrent reviews, repeat publication, version immutability.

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
