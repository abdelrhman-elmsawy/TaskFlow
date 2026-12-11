using TaskFlow.Api.Modules.Projects.DTOs;

namespace TaskFlow.Api.Modules.Projects.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>?> ListAsync(Guid workspaceId, CancellationToken cancellationToken);
    Task<ProjectResponse?> CreateAsync(Guid workspaceId, CreateProjectRequest request, CancellationToken cancellationToken);
}
