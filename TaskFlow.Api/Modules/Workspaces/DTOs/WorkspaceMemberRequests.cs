using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Workspaces.DTOs;

public sealed record UpdateWorkspaceMemberRoleRequest(
    [property: Required] string Role);

public sealed record WorkspaceMemberResponse(
    Guid UserId, string? DisplayName, string? Email, string Role, DateTime JoinedAtUtc);
