# 08 — Authorization, Isolation & Security

## Two independent access models
**Internal workspace membership:** user has context-specific `Owner`, `Admin`, `Member`, `Viewer` in `WorkspaceMembers`. `AspNetRoles` are not workspace roles.
**Client portal:** client-user is mapped to Client(s) and explicit `ClientProjectAccess`, never implicitly grants internal workspace visibility.

## Baseline permission map (review with team)
| Action | Owner | Admin | Member | Viewer | Client |
|---|---:|---:|---:|---:|---:|
| Read permitted workspace/project | Y | Y | Y | Y | Shared portal-only |
| Edit workspace settings | Y | Y | N | N | N |
| Archive workspace | Y | N | N | N | N |
| Manage workspace members/invitations | Y | Y | N | N | N |
| Create/edit/archive projects | Y | Y | limited scope* | N | N |
| Create/edit tasks | Y | Y | Y* | N | N |
| View internal reports | Y | Y | assigned scope* | N | N |
| Manage clients/deliverables | Y | Y | permitted role* | N | N |
| Review published deliverables | optional | optional | N | N | authorized client only |

`*` denotes additional project membership / feature-specific checks. Existing static `PermissionService` is **not** enough: resource association must be loaded server-side and verified.

## Invariants
1. Caller is authenticated where required, and user ID comes from identity claim only.
2. Confirm workspace membership for every workspace-scoped request; confirm project belongs to workspace.
3. For project-scoped data, enforce project visibility + project membership as required.
4. Project Member must be valid member of owning Workspace.
5. Client grants scoped by `(ClientId, ProjectId)` with same workspace; revoked clients lose access immediately.
6. Client responses are explicit allowlisted DTOs: never include internal notes, internal comments, private tasks, email lists, financial info without explicit share decision.
7. Never let clients choose arbitrary owner/workspace/member IDs to bypass isolation (IDOR).
8. Protect the last active workspace owner; role transfers require authorization and transaction.
9. Prevent unsafe HTML in user-generated content, server-side file type/size verification and private storage, antivirus where practical.
10. Password reset/invite tokens hashed where stored, single use, expiry + rate limit.

## Browser and operations
HTTPS, security headers, safe cookie settings, CSRF on cookie writes, strict CORS origins, rate limiting for auth/invites/contact, log scrubbing, environment secrets, least-privilege DB account, safe error messages, sensitive endpoints audited.

## Negative tests (mandatory)
User from Workspace A requests Project B; viewer attempts member role change; user supplies `Owner` role in JSON; removed member retains cached link; unauthorized client accesses unpublished file or another client's project; task assignee outside workspace; invite token replay/expiry; leaked download URL after access revoke.
