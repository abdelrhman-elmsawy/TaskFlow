using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Projects.DTOs;
using TaskFlow.Api.Modules.Projects.Services;
using TaskFlow.Api.Modules.Workspaces.Services;
using TaskFlow.Api.Tests.Modules.Clients;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class WorkspaceProjectServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task CreateWorkspace_CreatesOwnerMembershipAtomically()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var service = new WorkspaceService(db, new TestCurrentUser(userId, null));

        var result = await service.CreateAsync("Acme Team", CancellationToken.None);

        Assert.Equal(userId, result.OwnerUserId);
        Assert.Equal("Owner", result.Role);
        var workspace = await db.Workspaces.SingleAsync();
        var member = await db.WorkspaceMembers.SingleAsync();
        Assert.Equal(workspace.Id, member.WorkspaceId);
        Assert.Equal(userId, member.UserId);
        Assert.Equal("Owner", member.Role);
    }

    [Fact]
    public async Task ListWorkspaces_ReturnsOnlyActiveMembershipsForCurrentUser()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var own = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Own", Slug = "own", OwnerUserId = userId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var archived = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Archived", Slug = "archived", OwnerUserId = userId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow, IsArchived = true
        };
        var foreign = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Foreign", Slug = "foreign", OwnerUserId = otherUserId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.AddRange(own, archived, foreign);
        db.WorkspaceMembers.AddRange(
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember { WorkspaceId = own.Id, UserId = userId, Role = "Owner" },
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember { WorkspaceId = archived.Id, UserId = userId, Role = "Owner" },
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember { WorkspaceId = foreign.Id, UserId = otherUserId, Role = "Owner" });
        await db.SaveChangesAsync();

        var result = await new WorkspaceService(db, new TestCurrentUser(userId, null))
            .ListAsync(CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(own.Id, result[0].Id);
    }

    [Fact]
    public async Task CreateProject_RequiresWorkspaceOwnerOrAdminAndAddsCreatorAsMember()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = userId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        {
            WorkspaceId = workspace.Id, UserId = userId, Role = "Owner", JoinedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new ProjectService(db, new TestCurrentUser(userId, workspace.Id));
        var result = await service.CreateAsync(workspace.Id,
            new CreateProjectRequest("Website", "Client website"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(workspace.Id, result!.WorkspaceId);
        var project = await db.Projects.SingleAsync();
        var member = await db.ProjectMembers.SingleAsync();
        Assert.Equal(project.Id, member.ProjectId);
        Assert.Equal(userId, member.UserId);
    }

    [Fact]
    public async Task CreateProject_RejectsWorkspaceMemberWithoutAdminRole()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        {
            WorkspaceId = workspace.Id, UserId = userId, Role = "Member", JoinedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new ProjectService(db, new TestCurrentUser(userId, workspace.Id));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateAsync(
            workspace.Id, new CreateProjectRequest("Website", null), CancellationToken.None));
        Assert.Empty(await db.Projects.ToListAsync());
    }
}
