using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Workspaces.DTOs;

public sealed record CreateWorkspaceRequest(
    [property: Required, StringLength(120, MinimumLength = 2)] string Name);

public sealed record WorkspaceResponse(
    Guid Id, string Name, string Slug, Guid OwnerUserId, string Role, DateTime CreatedAtUtc);
