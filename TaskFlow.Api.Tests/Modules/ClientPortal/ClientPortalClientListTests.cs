using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.ClientPortal.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.ClientPortal;

public sealed class ClientPortalClientListTests
{
    private sealed class EmptyStorage : IPrivateFileStorage
    {
        public Task<StoredPrivateFile> SaveAsync(Stream source, long maxBytes, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken) => Task.FromResult<Stream?>(null);
        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact]
    public async Task ListClients_ReturnsOnlyActiveClientMappingsForCurrentUser()
    {
        await using var db = new TaskFlowDbContext(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var userId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = Guid.NewGuid().ToString("N"), OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var activeClient = new TaskFlow.Api.Modules.Clients.Entities.Client
        {
            CreatedByUserId = ownerId, Name = "Active", Company = "Active Co",
            Email = "active@example.com", NormalizedEmail = "ACTIVE@EXAMPLE.COM",
            Relationship = "corporate", Status = "active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        activeClient.WorkspaceId = workspace.Id;
        var archivedClient = new TaskFlow.Api.Modules.Clients.Entities.Client
        {
            CreatedByUserId = ownerId, Name = "Archived", Company = "Archived Co",
            Email = "archived@example.com", NormalizedEmail = "ARCHIVED@EXAMPLE.COM",
            Relationship = "corporate", Status = "archived", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        archivedClient.WorkspaceId = workspace.Id;
        db.Workspaces.Add(workspace);
        db.Clients.AddRange(activeClient, archivedClient);
        db.ClientUsers.AddRange(
            new TaskFlow.Api.Modules.Clients.Entities.ClientUser
            { ClientId = activeClient.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true },
            new TaskFlow.Api.Modules.Clients.Entities.ClientUser
            { ClientId = archivedClient.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true },
            new TaskFlow.Api.Modules.Clients.Entities.ClientUser
            { ClientId = activeClient.Id, UserId = Guid.NewGuid(), LinkedAtUtc = DateTime.UtcNow, IsActive = true });
        await db.SaveChangesAsync();

        var service = new ClientPortalService(db, new TestCurrentUser(userId, null), new EmptyStorage());
        var result = await service.ListClientsAsync(CancellationToken.None);
        Assert.Single(result);
        Assert.Equal(activeClient.Id, result[0].ClientId);
    }
}
