# Eman client activity and audit foundation

## Scope
The API records internal client-module events for client creation/update/archive/restore and contact creation/update/deletion. Each event is associated with a client and workspace and captures its actor exclusively from the authenticated current-user claims service.

## Atomicity
Audit events are staged in the same scoped DbContext as the owning client/contact mutation. The activity service deliberately does not call SaveChanges. The mutation service adds the business entity changes and audit event, then performs one SaveChanges call. A database failure therefore prevents either side of that unit of work from being persisted. This is a single SaveChanges unit; it does not claim distributed transaction behavior.

## Security and data minimization
- The caller cannot submit or override actor identity.
- The writer verifies that the current user is authenticated, has a GUID actor ID, and has a workspace claim matching the operation workspace.
- The writer verifies that the client belongs to that workspace (including newly-created tracked clients).
- Event metadata contains only a fixed module marker. Submitted names, email addresses, notes, credentials, tokens, storage keys, and other request values are not copied into audit payloads.
- Event timestamps are generated server-side in UTC.
- No update/delete API is exposed for audit events.
- These are internal workspace activity records, not a client-portal feed.

## Routes
GET /api/v1/workspaces/{workspaceId}/clients/{clientId}/activity?page=1&pageSize=20

The route requires an authenticated actor whose workspace_id claim matches workspaceId. Page must be positive and pageSize must be between 1 and 100. Events are ordered newest first. A client outside the caller's workspace returns 404; a workspace mismatch returns 403.

## Database
ClientActivityEvents has a client FK with restrictive delete behavior and indexes for workspace/client/time, workspace/time, and actor. A migration is intentionally not generated: the repository's migration/deployment strategy and shared schema ownership must be verified before schema deployment.

## Known authorization dependency
The current API context exposes a workspace_id claim, but the repository does not yet contain Ahmed's authoritative WorkspaceMember/ProjectMember permission service or membership query contract. Claim equality is a preliminary scope check, not a substitute for checking current membership, role, or revocation in the database. Client endpoints must receive that contract before they are considered production-ready for tenant authorization.

## Integration limitation
This foundation does not publish client notifications, send invitations, expose project access, or handle deliverable files. Those remain blocked on the authoritative identity/email, project/workspace ownership, and file-storage contracts owned by Mostafa and Ahmed.
