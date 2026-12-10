# 09 — Validation, Errors, Logging & Observability

## Validation layers
- DTO: required, email, max/min length, allowed enum values, pagination limits, date parsing.
- Service: cross-record invariants (membership, archive state, overlapping timer, duplicate invite, status transitions, cross-workspace references).
- DB: PK/FK/unique constraints, non-null and carefully selected check constraints.
- Explicitly return field-level errors. Avoid leaking PII in error messages.

## Middleware
`GlobalExceptionMiddleware` in original project catches unexpected exceptions and logs internal details, returning generic `ApiResponse<object>` 500. Do not use it to translate all domain errors into 500. Add typed not-found, conflict, forbidden, validation mappings (or use built-in ProblemDetails with a single frozen contract). Ensure logging is structured and includes correlation ID without passwords, reset tokens or raw private documents.

## Standard fields
`timestampUtc`, `traceId`, `method`, `pathTemplate`, `userId` if appropriate, `workspaceId` if accessible, `durationMs`, `statusCode`. Avoid logging raw query or body in auth routes.

## Observability readiness
Health check for process, optional readiness (database/external dependencies) protected in production; request latency; error-rate metrics; slow query inspection. Use `CancellationToken` throughout EF/email/file operations.

## Error examples
400 malformed request; 401 login required; 403 insufficient permission; 404 missing/not-visible resource; 409 duplicate membership, optimistic concurrency, active timer exists; 413 file too large; 415 unsupported MIME; 429 too many attempts; 500 generic exception only.
