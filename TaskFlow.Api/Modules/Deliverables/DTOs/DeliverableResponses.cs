namespace TaskFlow.Api.Modules.Deliverables.DTOs;

public sealed record DeliverableResponse(
    Guid Id, Guid ClientId, Guid ProjectId, string Title, string? Description, string? InternalNotes,
    string Status, Guid CreatedByUserId, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, DateTime? PublishedAtUtc);

public sealed record DeliverableVersionResponse(
    Guid Id, int VersionNumber, string OriginalFileName, string ContentType, long SizeBytes,
    string Sha256, Guid UploadedByUserId, DateTime CreatedAtUtc, DateTime? PublishedAtUtc);

public sealed record DeliverableListResponse(
    IReadOnlyList<DeliverableResponse> Items, int TotalCount, int Page, int PageSize);

public sealed record DeliverableDownload(Stream Content, string FileName, string ContentType);
