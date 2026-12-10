# Eman Clients API integration contract

The browser client in `frontend/js/services/api/clients-service.js` calls the real ASP.NET Core endpoints. It contains no fixtures, demo identities, local token persistence, or success fallback.

## Runtime configuration

The host application must configure the adapter after the real identity provider has established an authenticated session:

```js
window.TaskFlowClientsApi.configure({
  baseUrl: window.TASKFLOW_API_BASE_URL,
  getAccessToken: () => identitySession.getAccessToken(),
  getWorkspaceId: () => identitySession.getActiveWorkspaceId()
});
```

The example names above describe the required integration seam; they are not implemented identity APIs. The token must remain in memory and be supplied by the owning Identity implementation. Do not copy it into localStorage, sessionStorage, HTML, query strings, or logs. If identity or workspace context is unavailable, the adapter rejects the request instead of inventing a session.

## Implemented backend routes

All routes are workspace-scoped and require a valid Bearer JWT:

- `GET /api/v1/workspaces/{workspaceId}/clients?search=&status=all&page=1&pageSize=10`
- `GET /api/v1/workspaces/{workspaceId}/clients/{clientId}`
- `POST /api/v1/workspaces/{workspaceId}/clients`
- `PUT /api/v1/workspaces/{workspaceId}/clients/{clientId}`
- `POST /api/v1/workspaces/{workspaceId}/clients/{clientId}/archive`
- `POST /api/v1/workspaces/{workspaceId}/clients/{clientId}/restore`
- `GET|POST /api/v1/workspaces/{workspaceId}/clients/{clientId}/contacts`
- `PUT|DELETE /api/v1/workspaces/{workspaceId}/clients/{clientId}/contacts/{contactId}`
- `GET /api/v1/workspaces/{workspaceId}/clients/{clientId}/activity?page=1&pageSize=20`

Client request fields: `name`, `company`, `email`, `phone`, `jobTitle`, `notes`, `relationship` (`corporate` or `individual`). Contact fields: `name`, `email`, `phone`, `jobTitle`, `isPrimary`.

## Important integration blockers

- The repository currently has no real browser identity/login flow that issues the JWT required by this API. The identity owner must supply the actual in-memory token/session contract before the pages can call these routes as a signed-in user.
- Workspace membership/role authorization must be connected to the authoritative membership contract. The existing API currently checks authenticated user and matching workspace claim; this is not a substitute for membership/role/revocation validation.
- Project linking is intentionally absent from this adapter: the current Clients API has no project-link endpoint or authoritative project ownership contract.
- Client invitations are intentionally absent: the current backend has no invitation endpoint or email-delivery integration.
- The API base URL must be configured by the deployment environment. No localhost or production host is guessed.

Do not restore the old mock client service as a fallback. Pages must show a real loading/error/empty state until the identity and API configuration are available.
