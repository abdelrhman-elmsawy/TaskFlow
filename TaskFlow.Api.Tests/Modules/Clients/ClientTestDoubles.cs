using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Tests.Modules.Clients;

internal sealed class TestCurrentUser(Guid? userId, Guid? workspaceId, bool authenticated = true) : ICurrentUserService
{
    public Guid? UserId { get; } = userId;
    public Guid? WorkspaceId { get; } = workspaceId;
    public bool IsAuthenticated { get; } = authenticated;
}

internal sealed class NoOpClientActivityService : IClientActivityService
{
    public Task AddAsync(Guid workspaceId, Guid clientId, string action, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
