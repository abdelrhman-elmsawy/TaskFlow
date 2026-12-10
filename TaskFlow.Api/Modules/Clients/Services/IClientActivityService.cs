namespace TaskFlow.Api.Modules.Clients.Services;

public interface IClientActivityService
{
    Task RecordAsync(Guid workspaceId, Guid clientId, string action, CancellationToken cancellationToken);
}
