# إيمان محمد — Clients وDeliverables وClient Portal — Module master contract

## Ownership
Client CRUD and invitations, client-project access, portal read models, deliverable submission/versioning, reviews/approvals/change requests and portal activity.
Modules: Clients, Deliverables, ClientPortal

## Canonical entities
- `Client`
- `ClientUser`
- `ClientInvitation`
- `ClientProjectAccess`
- `Deliverable`
- `DeliverableVersion`
- `DeliverableReview`
- `ChangeRequest`
- `ClientActivityEvent`

## Suggested API endpoints (proposed, inspect current source and frontend before freezing)
- `GET /api/v1/workspaces/{id}/clients`
- `POST /api/v1/workspaces/{id}/clients`
- `POST /api/v1/clients/{id}/invite`
- `GET /api/v1/clients/{id}/projects`
- `POST /api/v1/projects/{id}/deliverables`
- `POST /api/v1/deliverables/{id}/versions`
- `POST /api/v1/deliverables/{id}/publish`
- `POST /api/v1/deliverables/{id}/reviews`
- `POST /api/v1/deliverables/{id}/change-requests`
- `GET /api/v1/client-portal/projects`
- `GET /api/v1/client-portal/activity`

## Cross-team dependencies
- Mostafa owns Identity, email delivery, file storage and client user login
- Ahmed owns ProjectId, WorkspaceId and internal permission rules
- Alaa provides tasks only via explicitly shared summary if approved
- Ahd exposes client-facing milestones only when explicitly allowed

## Critical hard constraints
- Resource-level authorization: public client portal cannot access internal tasks/notes or nonpublished versions; explicit project grants only.
- Edge cases: revoked grant, client A seeing B, concurrent reviews, repeat publication, version immutability.
- Cross-check frontend screens: CRM forms, client portal pages, deliverable versions, review and change requests.
- Single `TaskFlowDbContext`/Identity/Guid; no competing tables for cross-owner entities.
- No `TODO` pretending to be a finished API. Provide tests and actual running instructions.

## How to invoke each prompt
Attach this file + `00_GLOBAL_RULES_AND_CONTRACTS.md` + current relevant project source and module spec. Run prompts sequentially from `01_MODULE_EXECUTION_PROMPTS`, then screen acceptance prompts from `02_SCREEN_BY_SCREEN_PROMPTS`.
