# 05 — API Conventions

## Routing and transport
- Base prefix: `/api/v1`.
- JSON request/response bodies; use resource-oriented plural routes.
- Authenticated endpoints require the existing Identity/session strategy; public endpoints must be explicitly identified.
- Use standard HTTP semantics: GET reads, POST creates/actions, PUT/PATCH updates, DELETE only when deletion is an intentional domain operation.

## Response contracts
Use the existing shared `ApiResponse<T>`, `ApiError`, and `PagedResult<T>` contracts when they exist in the source foundation. Do not invent a competing envelope. API contract changes must be reflected in documentation and the Vanilla JS client together.

## Status codes
- `200 OK`: successful read/update/action with a representation.
- `201 Created`: resource created; include a Location header where applicable.
- `204 No Content`: successful operation without a body.
- `400 Bad Request`: invalid input or validation failure.
- `401 Unauthorized`: missing/invalid authentication.
- `403 Forbidden`: authenticated user lacks required permission.
- `404 Not Found`: absent resource or intentionally concealed inaccessible resource.
- `409 Conflict`: state transition, duplicate, uniqueness, concurrency, or invariant conflict.
- `413 Payload Too Large`: upload exceeds configured limits.
- `415 Unsupported Media Type`: unsupported upload/body content type.

## Lists
- Support bounded `page` and `pageSize`; clamp or reject invalid values consistently.
- Apply tenant and resource authorization before projection and pagination.
- Execute filters, ordering, and paging in SQL; never return unbounded lists.

## Validation and errors
- Validate required fields, lengths, normalized email, enum values, UTC date relationships, IDs, and file metadata.
- Return safe, stable error codes/messages. Do not expose stack traces, SQL details, secrets, token plaintext, or unrelated personal information.
- Use CancellationToken in asynchronous application/database operations.
