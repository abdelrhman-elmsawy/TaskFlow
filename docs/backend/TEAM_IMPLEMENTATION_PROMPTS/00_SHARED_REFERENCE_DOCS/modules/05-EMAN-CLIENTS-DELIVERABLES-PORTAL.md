# Eman Module — Clients, Deliverables & Client Portal

## Ownership
Eman owns client CRUD and invitations, client-project access, client portal read models, deliverable submission/versioning, reviews/approvals/change requests, and client activity.

## Canonical entities
`Client`, `ClientUser`, `ClientInvitation`, `ClientProjectAccess`, `Deliverable`, `DeliverableVersion`, `DeliverableReview`, `ChangeRequest`, and `ClientActivityEvent`.

## Proposed API surface
These routes are candidates until reconciled with the actual frontend and shared source contracts:
- `GET /api/v1/workspaces/{workspaceId}/clients`
- `POST /api/v1/workspaces/{workspaceId}/clients`
- `GET /api/v1/clients/{clientId}`
- `PUT /api/v1/clients/{clientId}`
- `POST /api/v1/clients/{clientId}/invite`
- `GET /api/v1/clients/{clientId}/projects`
- `POST /api/v1/projects/{projectId}/deliverables`
- `POST /api/v1/deliverables/{deliverableId}/versions`
- `POST /api/v1/deliverables/{deliverableId}/publish`
- `POST /api/v1/deliverables/{deliverableId}/reviews`
- `POST /api/v1/deliverables/{deliverableId}/change-requests`
- `GET /api/v1/client-portal/projects`
- `GET /api/v1/client-portal/activity`

## Dependencies
- Mostafa: Identity, email sending, file storage, and client-user login.
- Ahmed: authoritative `WorkspaceId`, `ProjectId`, and internal workspace/project permission contracts.
- Alaa: task data only through an explicitly agreed client-facing projection.
- Ahd: milestones only if they are explicitly marked client-visible and shared through a stable contract.

## Security and invariants
- Portal reads must never expose internal tasks, private notes, drafts, or unpublished versions.
- A client can access only projects explicitly granted to that client in the same workspace.
- Revoked grants take effect immediately.
- Review decisions use the authenticated client user identity, not an actor ID from the request.
- Published versions are immutable; repeated publication and concurrent review must be conflict-safe.
- Client A must never see Client B's data. Do not rely on obscurity or client-side filtering.
- Keep one TaskFlowDbContext, one Identity store, and GUID identity keys. Coordinate schema/migration ownership with the lead.
