using TaskFlow.Api.Modules.Workspaces.DTOs;

namespace TaskFlow.Api.Modules.Workspaces.Services;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceResponse>> ListAsync(CancellationToken cancellationToken);
    Task<WorkspaceResponse> CreateAsync(string name, CancellationToken cancellationToken);
}
