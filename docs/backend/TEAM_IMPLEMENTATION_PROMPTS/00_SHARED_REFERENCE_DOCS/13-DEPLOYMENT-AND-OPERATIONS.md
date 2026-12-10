# 13 — Deployment, Environment & Operations

## Environments
Development: LocalDB, dev-only email capture, local private file storage, test accounts.
Staging: isolated SQL database, valid HTTPS, configured SMTP/storage, seeded safe demo data.
Production: secrets manager/environment values, least-privileged DB login, TLS, CORS, restricted observability, backups, migration rollout.

## Release procedure
1. Restore/build/test clean commit; static secrets audit.
2. Back up DB; generate/review SQL migration script, do not run blind migrations on startup.
3. Set connection string and app identity secrets via environment or secret store.
4. Apply migrations in controlled manner; deploy API; exercise authenticated health and main API smoke flow.
5. Wire frontend base URL, credentials and CSRF configuration; validate origin restrictions and client-portal isolation.
6. Enable HTTPS/secure cookies, rate limits, error logging, file size caps, SMTP sender identity, durable storage.
7. Monitor errors/latency, verify backup restore procedure and prepare rollback for incompatible migrations.

## Minimum settings
`ConnectionStrings__DefaultConnection`, mail provider sender/credentials, file storage root/container, public frontend/base URL, allowed origins, ASPNETCORE_ENVIRONMENT, observability settings. **Do not place actual credentials in documents, Git, screenshots or ZIP.**

## File security
Store outside public web root or private object store; opaque generated keys; authenticate and authorize every download; limit size/type; no path traversal; no direct public link to sensitive client files.

## Readiness
A successful local migration is not production readiness. Require secure deployment config, tested access controls, reliable email or documented demo-only substitution, database backups and working end-to-end flows.
