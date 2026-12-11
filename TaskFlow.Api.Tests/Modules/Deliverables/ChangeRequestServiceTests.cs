using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Deliverables.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Deliverables;

public sealed class ChangeRequestServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task Owner_CanResolveOpenChangeRequest_AndFinalTransitionIsIdempotent()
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
            WorkspaceId = workspace.Id, Name = "Project", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var deliverable = new TaskFlow.Api.Modules.Deliverables.Entities.Deliverable
        {
            ProjectId = project.Id, ClientId = Guid.NewGuid(), Title = "Design",
            CreatedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var version = new TaskFlow.Api.Modules.Deliverables.Entities.DeliverableVersion
        {
            DeliverableId = deliverable.Id, VersionNumber = 1, StorageKey = Guid.NewGuid().ToString("N"),
            OriginalFileName = "design.pdf", ContentType = "application/pdf", SizeBytes = 10,
            Sha256 = new string('A', 64), UploadedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow
        };
        var request = new TaskFlow.Api.Modules.Deliverables.Entities.ChangeRequest
        {
            DeliverableVersionId = version.Id, CreatedByUserId = Guid.NewGuid(),
            Description = "Adjust the header", Status = "open", CreatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Projects.Add(project);
        db.Deliverables.Add(deliverable);
        db.DeliverableVersions.Add(version);
        db.ChangeRequests.Add(request);
        await db.SaveChangesAsync();

        var service = new ChangeRequestService(db, new TestCurrentUser(ownerId, workspace.Id));
        var list = await service.ListAsync(workspace.Id, deliverable.Id, CancellationToken.None);
        Assert.Single(list!);

        Assert.True(await service.UpdateStatusAsync(workspace.Id, deliverable.Id, request.Id, "resolved", CancellationToken.None));
        Assert.True(await service.UpdateStatusAsync(workspace.Id, deliverable.Id, request.Id, "resolved", CancellationToken.None));
        var saved = await db.ChangeRequests.SingleAsync();
        Assert.Equal("resolved", saved.Status);
        Assert.NotNull(saved.ResolvedAtUtc);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateStatusAsync(workspace.Id, deliverable.Id, request.Id, "rejected", CancellationToken.None));
    }

    [Fact]
    public async Task MemberWithoutProjectWriteRole_CannotResolveChangeRequest()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = "team", OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Project", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var deliverable = new TaskFlow.Api.Modules.Deliverables.Entities.Deliverable
        {
            ProjectId = project.Id, ClientId = Guid.NewGuid(), Title = "Design",
            CreatedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var version = new TaskFlow.Api.Modules.Deliverables.Entities.DeliverableVersion
        {
            DeliverableId = deliverable.Id, VersionNumber = 1, StorageKey = Guid.NewGuid().ToString("N"),
            OriginalFileName = "design.pdf", ContentType = "application/pdf", SizeBytes = 10,
            Sha256 = new string('A', 64), UploadedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow
        };
        var request = new TaskFlow.Api.Modules.Deliverables.Entities.ChangeRequest
        {
            DeliverableVersionId = version.Id, CreatedByUserId = Guid.NewGuid(),
            Description = "Adjust the header", Status = "open", CreatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = userId, Role = "Member" });
        db.Projects.Add(project);
        db.Deliverables.Add(deliverable);
        db.DeliverableVersions.Add(version);
        db.ChangeRequests.Add(request);
        await db.SaveChangesAsync();

        var service = new ChangeRequestService(db, new TestCurrentUser(userId, workspace.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateStatusAsync(workspace.Id, deliverable.Id, request.Id, "resolved", CancellationToken.None));
        Assert.Equal("open", (await db.ChangeRequests.SingleAsync()).Status);
    }
}
