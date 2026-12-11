using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.ClientPortal.DTOs;

public sealed record SubmitClientReviewRequest(
    [property: Required] Guid VersionId,
    [property: Required] string Decision,
    [property: StringLength(2000)] string? Comment,
    [property: Required, StringLength(100, MinimumLength = 8)] string IdempotencyKey);

public sealed record ClientReviewResponse(
    Guid Id, Guid DeliverableVersionId, string Decision, string? Comment, DateTime CreatedAtUtc);
