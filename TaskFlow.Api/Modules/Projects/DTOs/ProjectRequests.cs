using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Projects.DTOs;

public sealed record CreateProjectRequest(
    [property: Required, StringLength(160, MinimumLength = 2)] string Name,
    [property: StringLength(4000)] string? Description);

public sealed record UpdateProjectRequest(
    [property: Required, StringLength(160, MinimumLength = 2)] string Name,
    [property: StringLength(4000)] string? Description);

public sealed record ProjectResponse(
    Guid Id, Guid WorkspaceId, string Name, string? Description, string Status,
    Guid CreatedByUserId, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
