using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Workspaces.Services;
using TaskFlow.Api.Modules.Projects.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class ArchivedWorkspaceAccessTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task ArchivedWorkspace_DeniesMemberAdministration()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Archived", Slug = "archived", OwnerUserId = userId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow, IsArchived = true
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = userId, Role = "Owner" });
        await db.SaveChangesAsync();

        var service = new WorkspaceMemberService(db, new TestCurrentUser(userId, workspace.Id));
        Assert.Null(await service.ListAsync(workspace.Id, CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateRoleAsync(workspace.Id, Guid.NewGuid(), "Member", CancellationToken.None));
    }

    [Fact]
    public async Task ProjectMemberRead_DeniesUserWhoseWorkspaceMembershipIsMissing()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Id = workspaceId, Name = "Team", Slug = "team", OwnerUserId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspaceId, Name = "Project", CreatedByUserId = workspace.OwnerUserId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Projects.Add(project);
        db.ProjectMembers.Add(new TaskFlow.Api.Modules.Projects.Entities.ProjectMember
        { ProjectId = project.Id, UserId = userId, Role = "Member" });
        await db.SaveChangesAsync();

        var service = new ProjectMemberService(db, new TestCurrentUser(userId, workspaceId));
        Assert.Null(await service.ListAsync(workspaceId, project.Id, CancellationToken.None));
    }
}
