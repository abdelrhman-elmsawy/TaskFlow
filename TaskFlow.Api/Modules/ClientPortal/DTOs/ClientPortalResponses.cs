namespace TaskFlow.Api.Modules.ClientPortal.DTOs;

public sealed record ClientPortalClientResponse(Guid ClientId, string ClientName, string? Company);

public sealed record ClientPortalActivityResponse(string Action, string Summary, DateTime OccurredAtUtc);

public sealed record ClientPortalChangeRequestResponse(
    Guid Id, Guid DeliverableVersionId, string Description, string Status,
    DateTime CreatedAtUtc, DateTime? ResolvedAtUtc);

public sealed record ClientPortalProjectResponse(
    Guid ClientId, string ClientName, Guid ProjectId, string ProjectName, string? Description,
    DateTime UpdatedAtUtc, int PublishedDeliverableCount);

public sealed record ClientPortalVersionResponse(
    Guid Id, int VersionNumber, string FileName, string ContentType, long SizeBytes, DateTime PublishedAtUtc);

public sealed record ClientPortalDeliverableResponse(
    Guid Id, Guid ProjectId, string Title, string? Description, string Status,
    DateTime PublishedAtUtc, IReadOnlyList<ClientPortalVersionResponse> Versions);

public sealed record ClientPortalDownload(Stream Content, string FileName, string ContentType);
