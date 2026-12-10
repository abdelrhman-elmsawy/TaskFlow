# Eman client activity and audit foundation

## Scope
The API records internal client-module events for client creation/update/archive/restore and contact creation/update/deletion. Each event is associated with a client and workspace and captures its actor exclusively from the authenticated current-user claims service.

## Security and data minimization
- The caller cannot submit or override actor or workspace identity.
- The writer verifies the current user's workspace claim and verifies that the client belongs to that workspace.
- The read endpoint is authenticated and workspace-claim scoped; client existence is checked in the same workspace before querying events.
- Event metadata contains only a fixed module marker. Submitted names, email addresses, notes, credentials, tokens, storage keys, and other request values are not copied into audit payloads.
- Event timestamps are generated server-side in UTC.
- Audit events are append-only through the exposed application service; no update/delete API is exposed.
- These are internal workspace activity records, not a client-portal feed.

## Routes
GET /api/v1/workspaces/{workspaceId}/clients/{clientId}/activity?page=1&pageSize=20

The route requires an authenticated actor whose workspace_id claim matches workspaceId. Page must be positive and pageSize must be between 1 and 100. Events are ordered newest first. A client outside the caller's workspace returns 404; a workspace mismatch returns 403.

## Database
ClientActivityEvents has a client FK with restrictive delete behavior and indexes for workspace/client/time, workspace/time, and actor. A migration is intentionally not generated: the repository's migration/deployment strategy and shared schema ownership must be verified before schema deployment.

## Integration limitation
This foundation does not publish client notifications, send invitations, expose project access, or handle deliverable files. Those remain blocked on the authoritative identity/email, project/workspace ownership, and file-storage contracts owned by Mostafa and Ahmed.
