# Mostafa — Identity, Users, Notifications, Search, Dashboard & Public

**Existing scaffold modules:** Auth, Users, Notifications, Search, Dashboard, Public

**Status:** file names exist in scaffold; non-empty implementation must be verified individually.

## Feature work
- Register/login/logout, email confirmation/resend, forgot/reset password, sessions and profile/security/preferences.
- Unified current-user service, identity cookie authentication and CSRF for browser writes, error contract and shared `PermissionService` integrated with resource checks.
- Notifications list/read; search only returns authorized workspace/project/task data; dashboard aggregates authorized projects/tasks/time.
- Public contact form (rate-limited, validated), public landing dynamic content if actually needed.

## Core entities
`ApplicationUser`, `UserPreferences`, `UserSession` (if using session tracking), `Notification`, `PublicContactSubmission` (optional).

## Required tests
Credential validation, email enumeration/verification token reuse, unauthorized profile changes, session/logout behavior, notifications only by owner, search cross-tenant leakage, dashboard tenant isolation, request throttling.

## Coordination
Publish user GUID and session auth contract first. Collaborate with Ahmed on resource authorization. Own shared `Program.cs` registrations and integration merges. Real SMTP is optional for demo but NEVER claim messages were delivered if demo sender used.

## Files in supplied scaffold
- `Modules/Auth/Controllers/AuthController.cs` — EMPTY placeholder
- `Modules/Auth/Controllers/SessionsController.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/ChangePasswordRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/ForgotPasswordRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/LoginRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/LoginResponse.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/LogoutRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/RegisterRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/RegisterResponse.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/ResendVerificationRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/ResetPasswordRequest.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/SessionResponse.cs` — EMPTY placeholder
- `Modules/Auth/DTOs/VerifyEmailRequest.cs` — EMPTY placeholder
- `Modules/Auth/Services/AuthService.cs` — EMPTY placeholder
- `Modules/Auth/Services/EmailVerificationService.cs` — EMPTY placeholder
- `Modules/Auth/Services/IAuthService.cs` — EMPTY placeholder
- `Modules/Auth/Services/IEmailVerificationService.cs` — EMPTY placeholder
- `Modules/Auth/Services/IPasswordRecoveryService.cs` — EMPTY placeholder
- `Modules/Auth/Services/ISessionService.cs` — EMPTY placeholder
- `Modules/Auth/Services/PasswordRecoveryService.cs` — EMPTY placeholder
- `Modules/Auth/Services/SessionService.cs` — EMPTY placeholder
- `Modules/Auth/Validators/LoginRequestValidator.cs` — EMPTY placeholder
- `Modules/Auth/Validators/RegisterRequestValidator.cs` — EMPTY placeholder
- `Modules/Auth/Validators/ResetPasswordRequestValidator.cs` — EMPTY placeholder
- `Modules/Users/Controllers/UserPreferencesController.cs` — EMPTY placeholder
- `Modules/Users/Controllers/UserSecurityController.cs` — EMPTY placeholder
- `Modules/Users/Controllers/UsersController.cs` — EMPTY placeholder
- `Modules/Users/DTOs/AccountSecurityResponse.cs` — EMPTY placeholder
- `Modules/Users/DTOs/ChangeEmailRequest.cs` — EMPTY placeholder
- `Modules/Users/DTOs/CurrentUserResponse.cs` — EMPTY placeholder
- `Modules/Users/DTOs/UpdateAvatarRequest.cs` — EMPTY placeholder
- `Modules/Users/DTOs/UpdateNotificationPreferencesRequest.cs` — EMPTY placeholder
- `Modules/Users/DTOs/UpdatePreferencesRequest.cs` — EMPTY placeholder
- `Modules/Users/DTOs/UpdateProfileRequest.cs` — EMPTY placeholder
- `Modules/Users/DTOs/UserPreferencesResponse.cs` — EMPTY placeholder
- `Modules/Users/DTOs/UserProfileResponse.cs` — EMPTY placeholder
- `Modules/Users/Entities/UserNotificationPreferences.cs` — EMPTY placeholder
- `Modules/Users/Entities/UserPreferences.cs` — EMPTY placeholder
- `Modules/Users/Entities/UserSession.cs` — EMPTY placeholder
- `Modules/Users/Services/IUserPreferencesService.cs` — EMPTY placeholder
- `Modules/Users/Services/IUserProfileService.cs` — EMPTY placeholder
- `Modules/Users/Services/IUserSecurityService.cs` — EMPTY placeholder
- `Modules/Users/Services/UserPreferencesService.cs` — EMPTY placeholder
- `Modules/Users/Services/UserProfileService.cs` — EMPTY placeholder
- `Modules/Users/Services/UserSecurityService.cs` — EMPTY placeholder
- `Modules/Notifications/Controllers/NotificationsController.cs` — EMPTY placeholder
- `Modules/Notifications/DTOs/MarkNotificationReadRequest.cs` — EMPTY placeholder
- `Modules/Notifications/DTOs/NotificationListRequest.cs` — EMPTY placeholder
- `Modules/Notifications/DTOs/NotificationPreferencesRequest.cs` — EMPTY placeholder
- `Modules/Notifications/DTOs/NotificationResponse.cs` — EMPTY placeholder
- `Modules/Notifications/Entities/Notification.cs` — EMPTY placeholder
- `Modules/Notifications/Services/INotificationService.cs` — EMPTY placeholder
- `Modules/Notifications/Services/NotificationService.cs` — EMPTY placeholder
- `Modules/Search/Controllers/SearchController.cs` — EMPTY placeholder
- `Modules/Search/DTOs/GlobalSearchRequest.cs` — EMPTY placeholder
- `Modules/Search/DTOs/GlobalSearchResponse.cs` — EMPTY placeholder
- `Modules/Search/Services/ISearchService.cs` — EMPTY placeholder
- `Modules/Search/Services/SearchService.cs` — EMPTY placeholder
- `Modules/Dashboard/Controllers/DashboardController.cs` — EMPTY placeholder
- `Modules/Dashboard/DTOs/DashboardActivityResponse.cs` — EMPTY placeholder
- `Modules/Dashboard/DTOs/DashboardOverviewResponse.cs` — EMPTY placeholder
- `Modules/Dashboard/Services/DashboardService.cs` — EMPTY placeholder
- `Modules/Dashboard/Services/IDashboardService.cs` — EMPTY placeholder
- `Modules/Public/Controllers/ContactController.cs` — EMPTY placeholder
- `Modules/Public/Controllers/PublicContentController.cs` — EMPTY placeholder
- `Modules/Public/DTOs/ContactMessageRequest.cs` — EMPTY placeholder
- `Modules/Public/DTOs/FaqResponse.cs` — EMPTY placeholder
- `Modules/Public/DTOs/FeatureResponse.cs` — EMPTY placeholder
- `Modules/Public/DTOs/PricingResponse.cs` — EMPTY placeholder
- `Modules/Public/Entities/ContactMessage.cs` — EMPTY placeholder
- `Modules/Public/Services/ContactService.cs` — EMPTY placeholder
- `Modules/Public/Services/IContactService.cs` — EMPTY placeholder

## Definition of Done
Controller + request/response DTOs + service + entity/config + authorization + validation + migration (if relevant) + OpenAPI + tests + frontend smoke test; no silent mock substitutions.
