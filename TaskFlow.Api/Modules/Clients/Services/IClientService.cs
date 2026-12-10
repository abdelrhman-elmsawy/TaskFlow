using TaskFlow.Api.Modules.Clients.DTOs;

namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientService
{
    Task<ClientListResponse> ListAsync(Guid workspaceId, string? search, string? status, int page, int pageSize, CancellationToken cancellationToken);
    Task<ClientResponse?> GetAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken);
    Task<ClientResponse> CreateAsync(Guid workspaceId, Guid userId, CreateClientRequest request, CancellationToken cancellationToken);
    Task<ClientResponse?> UpdateAsync(Guid workspaceId, Guid clientId, UpdateClientRequest request, CancellationToken cancellationToken);
    Task<bool> SetArchivedAsync(Guid workspaceId, Guid clientId, bool archived, CancellationToken cancellationToken);
}
