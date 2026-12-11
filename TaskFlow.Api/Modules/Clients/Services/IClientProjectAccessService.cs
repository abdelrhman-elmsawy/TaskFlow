using TaskFlow.Api.Modules.Clients.DTOs;

namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientProjectAccessService
{
    Task<IReadOnlyList<ClientProjectAccessResponse>?> ListAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken);
    Task<ClientProjectAccessResponse?> GrantAsync(Guid workspaceId, Guid clientId, Guid projectId, CancellationToken cancellationToken);
    Task<bool> RevokeAsync(Guid workspaceId, Guid clientId, Guid projectId, CancellationToken cancellationToken);
}
