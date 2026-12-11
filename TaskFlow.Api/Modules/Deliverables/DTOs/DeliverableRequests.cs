using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Deliverables.DTOs;

public sealed record CreateDeliverableRequest(
    [property: Required] Guid ProjectId,
    [property: Required, StringLength(180, MinimumLength = 2)] string Title,
    [property: StringLength(4000)] string? Description,
    [property: StringLength(4000)] string? InternalNotes);

public sealed record UpdateDeliverableRequest(
    [property: Required, StringLength(180, MinimumLength = 2)] string Title,
    [property: StringLength(4000)] string? Description,
    [property: StringLength(4000)] string? InternalNotes);
