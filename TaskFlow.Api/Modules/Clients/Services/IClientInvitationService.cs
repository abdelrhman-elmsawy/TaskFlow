using TaskFlow.Api.Modules.Clients.DTOs;

namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientInvitationService
{
    Task<ClientInvitationDetailsResponse?> GetPendingAsync(string token, CancellationToken cancellationToken);
    Task<bool> DeclineAsync(string token, CancellationToken cancellationToken);
    Task<ClientInvitationResponse?> CreateAsync(Guid workspaceId, Guid clientId, string email, CancellationToken cancellationToken);
    Task<bool> RevokeAsync(Guid workspaceId, Guid clientId, Guid invitationId, CancellationToken cancellationToken);
    Task<bool> AcceptAsync(string token, CancellationToken cancellationToken);
}
