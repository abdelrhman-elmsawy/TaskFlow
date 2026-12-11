using TaskFlow.Api.Modules.Clients.DTOs;

namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientUserService
{
    Task<IReadOnlyList<ClientUserResponse>?> ListAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken);
    Task<bool> RevokeAsync(Guid workspaceId, Guid clientId, Guid userId, CancellationToken cancellationToken);
}
