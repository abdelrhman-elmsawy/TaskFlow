using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class ClientProjectAccessServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static Client NewClient(Guid workspaceId) => new()
    {
        WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
        Company = "Client Co", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
        Relationship = "corporate", Status = "active",
        CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
    };

    [Fact]
    public async Task Owner_CanGrantRevokeAndRestoreClientProjectAccess()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var client = NewClient(workspace.Id);
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Portal", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Clients.Add(client);
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var service = new ClientProjectAccessService(db, new TestCurrentUser(ownerId, workspace.Id));
        var granted = await service.GrantAsync(workspace.Id, client.Id, project.Id, CancellationToken.None);
        Assert.NotNull(granted);
        Assert.True(granted!.IsActive);

        Assert.True(await service.RevokeAsync(workspace.Id, client.Id, project.Id, CancellationToken.None));
        Assert.False((await db.ClientProjectAccesses.SingleAsync()).IsActive);

        var restored = await service.GrantAsync(workspace.Id, client.Id, project.Id, CancellationToken.None);
        Assert.True(restored!.IsActive);
        Assert.Null(restored.RevokedAtUtc);
        Assert.Single(await db.ClientProjectAccesses.ToListAsync());
    }

    [Fact]
    public async Task Grant_RejectsProjectFromDifferentWorkspace()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var client = NewClient(workspace.Id);
        var foreignProject = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = Guid.NewGuid(), Name = "Foreign", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Clients.Add(client);
        db.Projects.Add(foreignProject);
        await db.SaveChangesAsync();

        var service = new ClientProjectAccessService(db, new TestCurrentUser(ownerId, workspace.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GrantAsync(workspace.Id, client.Id, foreignProject.Id, CancellationToken.None));
    }

    [Fact]
    public async Task MemberWithoutAdminRole_CannotGrantClientProjectAccess()
    {
        await using var db = CreateDb();
        var memberId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var client = NewClient(workspace.Id);
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Portal", CreatedByUserId = workspace.OwnerUserId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = memberId, Role = "Member" });
        db.Clients.Add(client);
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var service = new ClientProjectAccessService(db, new TestCurrentUser(memberId, workspace.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GrantAsync(workspace.Id, client.Id, project.Id, CancellationToken.None));
    }
}
