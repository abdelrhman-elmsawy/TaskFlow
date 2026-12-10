# 05 — API Conventions and Contracts

## URL and versioning
`/api/v1/...`, nouns and resource identifiers; nesting is for resource-scoped operations. Document any deviations. Use ISO 8601 UTC timestamps, lowerCamelCase JSON, `Guid` IDs represented as strings.

## Success contract
```json
{"success":true,"message":"Workspace created successfully.","data":{"id":"7e48a3a9-2780-4725-bade-fd6ca1fa9df9","name":"My Creative Studio"},"errors":null}
```

## Validation error contract
```json
{"success":false,"message":"Validation failed.","data":null,"errors":{"name":["Workspace name is required."]}}
```

The existing `Common/Responses/ApiResponse.cs` is the baseline wrapper; `ApiError.cs` is a complementary type and must not introduce competing shapes. Normalize validation responses. A consistent RFC 7807 ProblemDetails alternative is acceptable **only if team agrees and frontend adapts**.

## Status codes
200 GET/update, 201 create + Location, 204 empty success, 400 malformed, 401 anonymous, 403 unauthorized for that action, 404 absent/hidden, 409 concurrency/conflict/duplicate, 422 business rule or validation if team chooses 422 convention, 429 rate limit, 500 unexpected. Never return HTTP 200 on actual server error.

## Pagination
`?page=1&pageSize=20&sort=updatedAt:desc` (max pageSize 100). Response uses `PagedResult<T>` with `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasPreviousPage`, `hasNextPage`. Apply `Skip/Take` in SQL query.

## Filtering
Use allowlisted query fields, no arbitrary EF expression or raw SQL from client. Search length bound; normalize strings; include archived only when specifically requested and authorized.

## Concurrency / idempotency
- Invite acceptance and deliverable review must reject duplicate consumption; ensure transactional state check.
- Avoid duplicate timer sessions per user; enforce at DB or transactional service.
- Use optimistic concurrency for sensitive updates; return 409 conflict or appropriate precondition response.

## Frontend integration
- Central `apiClient.js` handles cookies/headers, parsing, 401/403 handling, network timeout, field errors.
- If cookie auth: browser `credentials: 'include'` for cross-origin requests (plus exact CORS and anti-CSRF on writes); same-site hosting preferred.
- Never expose secret tokens in URL query logs; email invite tokens must be short-lived and one-time.
- Replace mock localStorage data with API-backed persistence; UI route changes don't imply API permissions.

## OpenAPI
Add controller/action summaries, request and response shapes, required auth, examples and standard errors. Publish dev OpenAPI; restrict production swagger exposure as appropriate.
