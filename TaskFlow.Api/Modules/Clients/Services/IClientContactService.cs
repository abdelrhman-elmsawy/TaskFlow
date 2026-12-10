using TaskFlow.Api.Modules.Clients.DTOs;

namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientContactService
{
    Task<IReadOnlyList<ClientContactResponse>?> ListAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken);
    Task<ClientContactResponse?> CreateAsync(Guid workspaceId, Guid clientId, CreateClientContactRequest request, CancellationToken cancellationToken);
    Task<ClientContactResponse?> UpdateAsync(Guid workspaceId, Guid clientId, Guid contactId, UpdateClientContactRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid workspaceId, Guid clientId, Guid contactId, CancellationToken cancellationToken);
}
