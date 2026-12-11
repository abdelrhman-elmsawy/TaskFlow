using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Workspaces.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class WorkspaceMemberServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Owner_CanChangeMemberRole_ButCannotDemoteWorkspaceOwner()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var secondOwnerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.AddRange(
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" },
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = memberId, Role = "Member" },
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = secondOwnerId, Role = "Owner" });
        await db.SaveChangesAsync();

        var service = new WorkspaceMemberService(db, new TestCurrentUser(ownerId, workspace.Id));
        Assert.True(await service.UpdateRoleAsync(workspace.Id, memberId, "Admin", CancellationToken.None));
        Assert.Equal("Admin", (await db.WorkspaceMembers.SingleAsync(x => x.UserId == memberId)).Role);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateRoleAsync(workspace.Id, secondOwnerId, "Member", CancellationToken.None));
    }

    [Fact]
    public async Task Admin_CannotAssignAdminRole()
    {
        await using var db = CreateDb();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.AddRange(
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = adminId, Role = "Admin" },
            new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspace.Id, UserId = targetId, Role = "Member" });
        await db.SaveChangesAsync();

        var service = new WorkspaceMemberService(db, new TestCurrentUser(adminId, workspace.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateRoleAsync(workspace.Id, targetId, "Admin", CancellationToken.None));
        Assert.Equal("Member", (await db.WorkspaceMembers.SingleAsync(x => x.UserId == targetId)).Role);
    }

    [Fact]
    public async Task RemovingWorkspaceMember_AlsoRevokesTheirProjectMemberships()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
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
            { WorkspaceId = workspace.Id, UserId = memberId, Role = "Member" });
        db.ProjectMembers.Add(new TaskFlow.Api.Modules.Projects.Entities.ProjectMember
        { ProjectId = project.Id, UserId = memberId, Role = "Member" });
        await db.SaveChangesAsync();

        var service = new WorkspaceMemberService(db, new TestCurrentUser(ownerId, workspace.Id));
        Assert.True(await service.RemoveAsync(workspace.Id, memberId, CancellationToken.None));
        Assert.Empty(await db.WorkspaceMembers.Where(x => x.UserId == memberId).ToListAsync());
        Assert.Empty(await db.ProjectMembers.Where(x => x.UserId == memberId).ToListAsync());
    }
}
