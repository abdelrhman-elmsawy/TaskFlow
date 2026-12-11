using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class ClientUserServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task WorkspaceAdmin_CanRevokeClientUserMappingWithoutDeletingHistory()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var userId = Guid.NewGuid();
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
        var mapping = new TaskFlow.Api.Modules.Clients.Entities.ClientUser
        { ClientId = client.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Clients.Add(client);
        db.ClientUsers.Add(mapping);
        await db.SaveChangesAsync();

        var service = new ClientUserService(db, new TestCurrentUser(ownerId, workspace.Id));
        Assert.True(await service.RevokeAsync(workspace.Id, client.Id, userId, CancellationToken.None));
        Assert.True(await service.RevokeAsync(workspace.Id, client.Id, userId, CancellationToken.None));
        var persisted = await db.ClientUsers.SingleAsync();
        Assert.False(persisted.IsActive);
        Assert.NotNull(persisted.RevokedAtUtc);
    }
}
