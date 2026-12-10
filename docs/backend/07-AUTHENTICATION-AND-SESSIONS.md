# 07 — Identity, Authentication, Email Verification, Sessions

## Baseline already in source
`ApplicationUser : IdentityUser<Guid>`; `TaskFlowDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`; `Program.cs` configures SQL Server, IdentityCore, roles, stores and Identity cookie authentication. The source inspection confirms registration but **not** a functioning Auth controller (its scaffold file is empty).

## Required flows
**Register:** validate full name, normalized email uniqueness, password + confirm; call `UserManager.CreateAsync`; do not reveal raw password or hash; create verification token; send email through configured `IEmailService`; respond 201 or accepted per contract. Confirmed email required for normal sign-in as configured.

**Verify email:** validate user+token, single-use semantics where practical, call `ConfirmEmailAsync`; avoid token leakage in logs; safe confirmation page.

**Login:** validate credentials via `SignInManager`; enforce email confirmation, lockout and generic errors; apply cookie session policy; configure secure, HttpOnly, SameSite, cookie expiry and anti-CSRF for state-changing routes. Never store password in browser or localStorage.

**Forgot/reset password:** return generic response even for nonexistent email; generate time-limited reset token, deliver via email; validate token and update password using Identity; revoke/expire prior sessions according to policy.

**Logout/session revoke:** sign out cookie, revoke any server-tracked session if implemented; no leaked refresh/session credentials.

**Profile/security:** authorized get/update own profile, change password requires old password, email change requires re-verification, duplicate/email conflict handled.

## Cookies & frontend
Preferred same-site hosting to reduce cross-origin/CSRF complexity. If origins differ: explicit CORS allowed origins, credentials, anti-forgery token strategy, secure cookies and HTTPS. Keep `UseAuthentication()` before `UseAuthorization()`. Ensure `.AddIdentityCookies()` registration is complete and consistent; test actual login roundtrip.

## Tests
Duplicate register; weak password; invalid email; wrong login; unverified email; lockout behavior; forgotten password enumeration prevention; expired/invalid reset; session expiry; logout; CSRF write rejection; unauthorized profile access; password never leaked in response or logging.
