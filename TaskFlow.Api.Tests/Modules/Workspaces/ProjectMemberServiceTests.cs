using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Projects.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class ProjectMemberServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task AddProjectMember_RequiresTargetWorkspaceMembership()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Website", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Projects.Add(project);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        await db.SaveChangesAsync();

        var service = new ProjectMemberService(db, new TestCurrentUser(ownerId, workspace.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddAsync(workspace.Id, project.Id, targetId, "Member", CancellationToken.None));
        Assert.Empty(await db.ProjectMembers.ToListAsync());
    }

    [Fact]
    public async Task AddProjectMember_CreatesMembershipForExistingWorkspaceMember()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Website", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Projects.Add(project);
        db.WorkspaceMembers.AddRange(
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" },
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = targetId, Role = "Member" });
        await db.SaveChangesAsync();

        var service = new ProjectMemberService(db, new TestCurrentUser(ownerId, workspace.Id));
        Assert.True(await service.AddAsync(workspace.Id, project.Id, targetId, "Viewer", CancellationToken.None));
        var member = await db.ProjectMembers.SingleAsync();
        Assert.Equal(targetId, member.UserId);
        Assert.Equal("Viewer", member.Role);
    }
}
