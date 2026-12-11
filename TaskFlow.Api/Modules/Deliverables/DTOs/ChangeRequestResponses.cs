namespace TaskFlow.Api.Modules.Deliverables.DTOs;

public sealed record ChangeRequestResponse(
    Guid Id, Guid DeliverableVersionId, string Description, string Status,
    Guid CreatedByUserId, DateTime CreatedAtUtc, DateTime? ResolvedAtUtc);

public sealed record UpdateChangeRequestStatusRequest(string Status);
