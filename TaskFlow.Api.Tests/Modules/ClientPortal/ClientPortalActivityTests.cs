using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.ClientPortal.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.ClientPortal;

public sealed class ClientPortalActivityTests
{
    private sealed class EmptyStorage : IPrivateFileStorage
    {
        public Task<StoredPrivateFile> SaveAsync(Stream source, long maxBytes, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken) => Task.FromResult<Stream?>(null);
        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact]
    public async Task ActivityFeed_OnlyReturnsEventsForActiveGrantedProjects()
    {
        await using var db = new TaskFlowDbContext(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var userId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var client = new TaskFlow.Api.Modules.Clients.Entities.Client
        {
            WorkspaceId = workspace.Id, CreatedByUserId = ownerId, Name = "Client", Company = "Client Co",
            Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            Relationship = "corporate", Status = "active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Granted", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var otherProject = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Revoked", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Clients.Add(client);
        db.Projects.AddRange(project, otherProject);
        db.ClientUsers.Add(new TaskFlow.Api.Modules.Clients.Entities.ClientUser
        { ClientId = client.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true });
        db.ClientProjectAccesses.AddRange(
            new TaskFlow.Api.Modules.Clients.Entities.ClientProjectAccess
            { ClientId = client.Id, ProjectId = project.Id, GrantedByUserId = ownerId, GrantedAtUtc = DateTime.UtcNow },
            new TaskFlow.Api.Modules.Clients.Entities.ClientProjectAccess
            { ClientId = client.Id, ProjectId = otherProject.Id, GrantedByUserId = ownerId, GrantedAtUtc = DateTime.UtcNow, IsActive = false, RevokedAtUtc = DateTime.UtcNow });
        db.ClientActivityEvents.AddRange(
            new TaskFlow.Api.Modules.Clients.Entities.ClientActivityEvent
            { WorkspaceId = workspace.Id, ClientId = client.Id, ProjectId = project.Id, ActorUserId = userId, Action = "DeliverablePublished", OccurredAtUtc = DateTime.UtcNow },
            new TaskFlow.Api.Modules.Clients.Entities.ClientActivityEvent
            { WorkspaceId = workspace.Id, ClientId = client.Id, ProjectId = otherProject.Id, ActorUserId = userId, Action = "DeliverableApproved", OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var service = new ClientPortalService(db, new TestCurrentUser(userId, null), new EmptyStorage());
        var activity = await service.ListActivityAsync(client.Id, 1, 20, CancellationToken.None);

        var item = Assert.Single(activity!);
        Assert.Equal("DeliverablePublished", item.Action);
        Assert.Equal("A deliverable was published", item.Summary);
    }
}
