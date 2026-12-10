# 14 — Final Project Acceptance Checklist

## Foundation
- [ ] `dotnet restore/build/test` succeeds from clean checkout.
- [ ] SQL Server migrations apply to new database without manual table creation.
- [ ] No secrets committed, configuration environments documented.
- [ ] OpenAPI lists all implemented endpoints and correct auth requirements.
- [ ] API responses, errors and pagination use frozen contract.

## Identity & access
- [ ] Register, verify email, login/logout, reset password and profile changes work.
- [ ] Incorrect/unverified credentials and rate-limit cases handled securely.
- [ ] Workspace role assigned and verified server side, not request-trusted.
- [ ] Two workspace users cannot access each other's private data.

## Collaboration
- [ ] Workspaces/projects/tasks CRUD persisted and archived properly.
- [ ] Membership and invitation flows valid; last owner protected.
- [ ] Kanban status/position persisted; checklist/comment functionality real.
- [ ] Timer and time entries correct on restart and invalid ranges.
- [ ] Reports reflect actual authorized data, not UI mock numbers.

## Client delivery
- [ ] Client grant and revocation effective.
- [ ] Draft deliverables and internal notes hidden in portal.
- [ ] Published versions/reviews/change requests persisted and audited.
- [ ] File uploads/downloads bounded and permission checked.

## Integration & release
- [ ] Each frontend page needing backend uses API, not localStorage mock as source.
- [ ] UI has loading, validation, error, empty and forbidden states.
- [ ] End-to-end demo from user signup to client review works on clean data.
- [ ] Build/tests/security negative cases executed, results recorded in handover.
