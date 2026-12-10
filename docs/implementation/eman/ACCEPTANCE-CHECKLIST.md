# Eman Modules — Acceptance Checklist

## Clients
- [ ] Workspace-scoped client CRUD, search, archive/status and bounded SQL pagination.
- [ ] Normalized email and agreed uniqueness rule per workspace.
- [ ] Contact data visible only to authorized workspace members.
- [ ] Invitations use hashed, expiring, single-use, revocable tokens; identity mapping is delegated to the shared Identity contract.
- [ ] Client membership and project grants are verified server-side.

## Client project access
- [ ] Client and project belong to the same workspace.
- [ ] Grant/revoke is authorized and auditable.
- [ ] Revocation blocks access immediately, including cached/read-model paths.
- [ ] A client cannot infer or access another client's project records.

## Deliverables
- [ ] Draft/submission/publication lifecycle uses explicit allowed transitions.
- [ ] Versions are immutable and uniquely numbered per deliverable.
- [ ] File upload validates size, content type/signature, extension, and safe storage key.
- [ ] Storage is private; downloads require current resource authorization.
- [ ] Only published versions can be included in client-portal projections.

## Reviews and change requests
- [ ] Reviewer identity comes from authenticated claims, never the request body.
- [ ] Duplicate/concurrent review transitions return safe conflict responses.
- [ ] Approval/rejection comments and change-request states are validated and audited.
- [ ] Repeated publish or stale-version actions are idempotent or conflict-safe by contract.

## Client Portal
- [ ] All queries start from the authenticated ClientUser mapping and explicit active grants.
- [ ] No internal tasks, private notes, workspace-only activity, drafts or unpublished versions are exposed.
- [ ] Milestones are visible only through a project-owner-approved client-visible projection.
- [ ] Client A cannot access Client B; cross-workspace/project IDs are covered by negative tests.

## Tests and integration
- [ ] Happy path, invalid input, unauthenticated, forbidden, not-found, conflict, revoked access, cross-tenant access, upload abuse, concurrent review and immutable version tests.
- [ ] API response envelope and status codes match the shared API contracts.
- [ ] Vanilla JS uses the configured credentials/CSRF strategy and handles loading/empty/error states.
- [ ] `dotnet build` and `dotnet test` executed successfully; evidence recorded.
- [ ] Migration reviewed by project lead with rollback notes.
- [ ] README and API docs distinguish implemented functionality from planned functionality.
