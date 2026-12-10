# Acceptance and handoff checklist — مصطفى — قائد الفريق / Identity وShared Backend

## Required demo
- [ ] `POST /api/v1/auth/register` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/auth/login` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/auth/logout` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/auth/verify-email` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/auth/forgot-password` authorization and valid positive/negative request tested
- [ ] `POST /api/v1/auth/reset-password` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/users/me` authorization and valid positive/negative request tested
- [ ] `PATCH /api/v1/users/me` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/notifications` authorization and valid positive/negative request tested
- [ ] `PATCH /api/v1/notifications/{id}/read` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/search` authorization and valid positive/negative request tested
- [ ] `GET /api/v1/dashboard/overview` authorization and valid positive/negative request tested

## Cross-cutting gates
- [ ] `dotnet build` successful on actual .NET 10 SDK, result recorded.
- [ ] Tests run: pass/fail and exact commands provided.
- [ ] No duplicate `DbContext` / Identity user / cross-owner tables.
- [ ] No unauthorized workspace or client disclosure.
- [ ] No hard-coded secrets, token plaintext or unsafe files.
- [ ] Each API has consistent JSON/status/error contract.
- [ ] CRUD persistence observed across restart when applicable.
- [ ] SQL indexes/unique FKs and migrations reviewed with team lead.
- [ ] Frontend integrates and handles 401/403/404/409, loading, empty and validation states.
- [ ] README/PR lists files changed, assumptions, remaining tasks.

## Frontend screen coverage
- [ ] `overview` backend flow verified against actual frontend source
- [ ] `global_search` backend flow verified against actual frontend source
- [ ] `notifications` backend flow verified against actual frontend source
- [ ] `account_menu` backend flow verified against actual frontend source
- [ ] `my_profile` backend flow verified against actual frontend source
- [ ] `account_security` backend flow verified against actual frontend source
- [ ] `change_password` backend flow verified against actual frontend source
- [ ] `change_email` backend flow verified against actual frontend source
- [ ] `preferences` backend flow verified against actual frontend source
- [ ] `notification_settings` backend flow verified against actual frontend source
- [ ] `my_account` backend flow verified against actual frontend source
- [ ] `data_privacy` backend flow verified against actual frontend source
- [ ] `delete_account` backend flow verified against actual frontend source
- [ ] `shared_forms` backend flow verified against actual frontend source
- [ ] `advanced_controls` backend flow verified against actual frontend source
- [ ] `modals_drawers` backend flow verified against actual frontend source
- [ ] `ui_feedback` backend flow verified against actual frontend source
- [ ] `mobile_navigation` backend flow verified against actual frontend source
