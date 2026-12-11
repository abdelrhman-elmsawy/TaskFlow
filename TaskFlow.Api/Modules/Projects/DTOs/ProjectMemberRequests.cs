using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Projects.DTOs;

public sealed record AddProjectMemberRequest(
    [property: Required] Guid UserId,
    [property: Required] string Role);

public sealed record ProjectMemberResponse(
    Guid UserId, string? DisplayName, string? Email, string Role, DateTime AddedAtUtc);
