# Eman — Clients, Deliverables, Client Portal

**Existing scaffold modules:** Clients, Deliverables, ClientPortal

**Status:** file names exist in scaffold; non-empty implementation must be verified individually.

## Feature work
- Clients CRUD, contacts, invite client user and link client to permitted project(s).
- Client portal home/project overview/milestones/activity; explicit ClientProjectAccess check on each query.
- Deliverables, versions, secure upload/download, publish/unpublish allowed version, review (approved / changes requested) and change requests with history.
- Prevent accidental internal task/comment/participant/private file exposure to portal.

## Core entities
`Client`, `ClientContact`, `ClientUser`, `ClientInvitation`, `ClientProjectAccess`, `Deliverable`, `DeliverableVersion`, `DeliverableReview`, `ChangeRequest`.

## Required tests
Cross-client data leak; revoked grant; draft versions hidden; unauthorized file access; replayed invite; duplicate review conflict; approval state transitions; client cannot edit internal resource.

## Coordination
Consumes Identity user GUID from Mostafa and ProjectId/workspace from Ahmed; Alaa/Ahd milestone/task data exposed only through explicitly approved client DTOs.

## Files in supplied scaffold
- `Modules/Clients/Controllers/ClientContactsController.cs` — EMPTY placeholder
- `Modules/Clients/Controllers/ClientInvitationsController.cs` — EMPTY placeholder
- `Modules/Clients/Controllers/ClientProjectAccessController.cs` — EMPTY placeholder
- `Modules/Clients/Controllers/ClientsController.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/ClientContactResponse.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/ClientDetailsResponse.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/ClientInvitationResponse.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/ClientListRequest.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/ClientProjectAccessResponse.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/ClientResponse.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/CreateClientContactRequest.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/CreateClientRequest.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/GrantClientProjectAccessRequest.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/InviteClientRequest.cs` — EMPTY placeholder
- `Modules/Clients/DTOs/UpdateClientRequest.cs` — EMPTY placeholder
- `Modules/Clients/Entities/Client.cs` — EMPTY placeholder
- `Modules/Clients/Entities/ClientContact.cs` — EMPTY placeholder
- `Modules/Clients/Entities/ClientInvitation.cs` — EMPTY placeholder
- `Modules/Clients/Entities/ClientProjectAccess.cs` — EMPTY placeholder
- `Modules/Clients/Services/ClientAccessManagementService.cs` — EMPTY placeholder
- `Modules/Clients/Services/ClientContactService.cs` — EMPTY placeholder
- `Modules/Clients/Services/ClientInvitationService.cs` — EMPTY placeholder
- `Modules/Clients/Services/ClientService.cs` — EMPTY placeholder
- `Modules/Clients/Services/IClientAccessManagementService.cs` — EMPTY placeholder
- `Modules/Clients/Services/IClientContactService.cs` — EMPTY placeholder
- `Modules/Clients/Services/IClientInvitationService.cs` — EMPTY placeholder
- `Modules/Clients/Services/IClientService.cs` — EMPTY placeholder
- `Modules/Clients/Validators/CreateClientRequestValidator.cs` — EMPTY placeholder
- `Modules/Clients/Validators/InviteClientRequestValidator.cs` — EMPTY placeholder
- `Modules/Deliverables/Controllers/ChangeRequestsController.cs` — EMPTY placeholder
- `Modules/Deliverables/Controllers/DeliverableReviewsController.cs` — EMPTY placeholder
- `Modules/Deliverables/Controllers/DeliverableVersionsController.cs` — EMPTY placeholder
- `Modules/Deliverables/Controllers/DeliverablesController.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/ChangeRequestResponse.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/CreateChangeRequestRequest.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/CreateDeliverableRequest.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/CreateDeliverableReviewRequest.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/DeliverableDetailsResponse.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/DeliverableResponse.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/DeliverableReviewResponse.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/DeliverableVersionResponse.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/PublishDeliverableRequest.cs` — EMPTY placeholder
- `Modules/Deliverables/DTOs/UpdateDeliverableRequest.cs` — EMPTY placeholder
- `Modules/Deliverables/Entities/ChangeRequest.cs` — EMPTY placeholder
- `Modules/Deliverables/Entities/Deliverable.cs` — EMPTY placeholder
- `Modules/Deliverables/Entities/DeliverableReview.cs` — EMPTY placeholder
- `Modules/Deliverables/Entities/DeliverableVersion.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/ChangeRequestService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/DeliverableReviewService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/DeliverableService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/DeliverableVersionService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/IChangeRequestService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/IDeliverableReviewService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/IDeliverableService.cs` — EMPTY placeholder
- `Modules/Deliverables/Services/IDeliverableVersionService.cs` — EMPTY placeholder
- `Modules/ClientPortal/Controllers/ClientPortalController.cs` — EMPTY placeholder
- `Modules/ClientPortal/Controllers/ClientPortalDeliverablesController.cs` — EMPTY placeholder
- `Modules/ClientPortal/Controllers/ClientPortalProjectsController.cs` — EMPTY placeholder
- `Modules/ClientPortal/Controllers/ClientPortalReviewsController.cs` — EMPTY placeholder
- `Modules/ClientPortal/DTOs/ClientPortalDashboardResponse.cs` — EMPTY placeholder
- `Modules/ClientPortal/DTOs/ClientPortalDeliverableResponse.cs` — EMPTY placeholder
- `Modules/ClientPortal/DTOs/ClientPortalProjectResponse.cs` — EMPTY placeholder
- `Modules/ClientPortal/DTOs/ClientPortalReviewRequest.cs` — EMPTY placeholder
- `Modules/ClientPortal/Services/ClientPortalService.cs` — EMPTY placeholder
- `Modules/ClientPortal/Services/IClientPortalService.cs` — EMPTY placeholder

## Definition of Done
Controller + request/response DTOs + service + entity/config + authorization + validation + migration (if relevant) + OpenAPI + tests + frontend smoke test; no silent mock substitutions.
