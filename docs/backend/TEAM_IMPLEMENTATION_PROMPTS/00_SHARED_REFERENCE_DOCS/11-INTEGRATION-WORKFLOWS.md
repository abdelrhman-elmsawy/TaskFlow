# 11 — Cross-Module Workflows & Frontend Integration

## Main flow (internal)
1. Identity creates User GUID and verifies email.
2. Workspace service creates workspace + owner membership in one transaction.
3. Workspace member invitation with short-lived, hashed acceptance token; accepting links existing/new verified user to workspace membership.
4. Project created in workspace; project access derives from both workspace role and project membership/visibility rules.
5. Task created inside project; assignment validates workspace and project access; board move persists status/column/order and activity event.
6. Time entry references project and optional task; report queries aggregate only authorized rows.

## Client delivery flow
1. Workspace admin creates Client.
2. Client user invitation accepted through Identity linked to Client record.
3. Admin grants ClientProjectAccess to one or more projects.
4. Internal member creates draft Deliverable and uploads version.
5. Publish marks specific immutable version as visible and triggers notification.
6. Authorized client accesses only published DTOs and review endpoint.
7. Review can approve or request change; resulting activity is visible to proper internal team members.
8. Revoking access immediately hides project/deliverable APIs and download streams.

## Events/notifications (simple MVP)
Use synchronous domain application event handling or transactional event table/outbox if reliable external delivery needed. Publish notifications for member invite, project assigned, task assigned, deliverable published, review completed. Don't block database transaction waiting for real SMTP delivery; retry asynchronously if infrastructure exists.

## Vanilla JS integration
A single `apiClient` module handles `fetch`, response schema, credentials, 401 redirect and CSRF; feature modules receive standardized DTOs. No localStorage as authoritative source for roles, members, tasks or client access. For forms: disable duplicate submit, show field errors, present success, refetch or update state, handle 409/403, show loading skeleton and empty state.

## API-first ownership agreements
User GUID contract (Mostafa), WorkspaceId/ProjectId (Ahmed), TaskId/board statuses (Alaa), DateTime/time report fields (Ahd), ClientId/published versions (Eman). Freeze enums and wire names early. Avoid merging separate endpoint namespaces for same resource.
