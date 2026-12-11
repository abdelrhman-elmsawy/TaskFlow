using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Projects.DTOs;
using TaskFlow.Api.Modules.Projects.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class ProjectLifecycleServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Owner_CanUpdateArchiveAndRestoreProject()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Old name", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var service = new ProjectService(db, new TestCurrentUser(ownerId, workspace.Id));
        var updated = await service.UpdateAsync(workspace.Id, project.Id,
            new UpdateProjectRequest("New name", "Updated description"), CancellationToken.None);
        Assert.Equal("New name", updated!.Name);
        Assert.Equal("Updated description", updated.Description);

        Assert.True(await service.SetArchivedAsync(workspace.Id, project.Id, true, CancellationToken.None));
        var archived = await db.Projects.SingleAsync();
        Assert.Equal("archived", archived.Status);
        Assert.NotNull(archived.ArchivedAtUtc);

        Assert.True(await service.SetArchivedAsync(workspace.Id, project.Id, false, CancellationToken.None));
        var restored = await db.Projects.SingleAsync();
        Assert.Equal("active", restored.Status);
        Assert.Null(restored.ArchivedAtUtc);
    }

    [Fact]
    public async Task WorkspaceMemberWithoutAdminRole_CannotUpdateProject()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Project", CreatedByUserId = workspace.OwnerUserId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = userId, Role = "Member" });
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var service = new ProjectService(db, new TestCurrentUser(userId, workspace.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateAsync(
            workspace.Id, project.Id, new UpdateProjectRequest("Changed", null), CancellationToken.None));
    }
}
