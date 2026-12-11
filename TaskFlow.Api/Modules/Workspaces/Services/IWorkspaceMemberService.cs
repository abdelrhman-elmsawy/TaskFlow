using TaskFlow.Api.Modules.Workspaces.DTOs;

namespace TaskFlow.Api.Modules.Workspaces.Services;

public interface IWorkspaceMemberService
{
    Task<IReadOnlyList<WorkspaceMemberResponse>?> ListAsync(Guid workspaceId, CancellationToken cancellationToken);
    Task<bool> UpdateRoleAsync(Guid workspaceId, Guid targetUserId, string role, CancellationToken cancellationToken);
    Task<bool> RemoveAsync(Guid workspaceId, Guid targetUserId, CancellationToken cancellationToken);
}
