namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientActivityService
{
    Task AddAsync(Guid workspaceId, Guid clientId, string action, CancellationToken cancellationToken);
}
