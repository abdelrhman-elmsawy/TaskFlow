using TaskFlow.Api.Modules.Projects.DTOs;

namespace TaskFlow.Api.Modules.Projects.Services;

public interface IProjectMemberService
{
    Task<IReadOnlyList<ProjectMemberResponse>?> ListAsync(Guid workspaceId, Guid projectId, CancellationToken cancellationToken);
    Task<bool> AddAsync(Guid workspaceId, Guid projectId, Guid targetUserId, string role, CancellationToken cancellationToken);
    Task<bool> RemoveAsync(Guid workspaceId, Guid projectId, Guid targetUserId, CancellationToken cancellationToken);
}
