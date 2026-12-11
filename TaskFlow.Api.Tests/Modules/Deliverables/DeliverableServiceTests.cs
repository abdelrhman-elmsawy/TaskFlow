using System.Text;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Files;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Deliverables.DTOs;
using TaskFlow.Api.Modules.Deliverables.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Deliverables;

public sealed class DeliverableServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<(TaskFlowDbContext Db, Guid WorkspaceId, Guid OwnerId, Guid ClientId, Guid ProjectId)> SeedAsync()
    {
        var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = Guid.NewGuid().ToString("N"), OwnerUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var client = new Client
        {
            WorkspaceId = workspace.Id, CreatedByUserId = ownerId, Name = "Client", Company = "Client Co",
            Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            Relationship = "corporate", Status = "active", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var project = new TaskFlow.Api.Modules.Projects.Entities.Project
        {
            WorkspaceId = workspace.Id, Name = "Website", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
        { WorkspaceId = workspace.Id, UserId = ownerId, Role = "Owner" });
        db.Clients.Add(client);
        db.Projects.Add(project);
        db.ClientProjectAccesses.Add(new ClientProjectAccess
        { ClientId = client.Id, ProjectId = project.Id, GrantedByUserId = ownerId, GrantedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        return (db, workspace.Id, ownerId, client.Id, project.Id);
    }

    [Fact]
    public async Task CreateUploadSubmitAndPublish_EnforcesLifecycleAndStoresPrivateVersion()
    {
        var (db, workspaceId, ownerId, clientId, projectId) = await SeedAsync();
        var root = Path.Combine(Path.GetTempPath(), "taskflow-deliverable-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalPrivateFileStorage(root, null);
            var service = new DeliverableService(db, new TestCurrentUser(ownerId, workspaceId), storage);
            var deliverable = await service.CreateAsync(workspaceId, clientId,
                new CreateDeliverableRequest(projectId, "Homepage", "Homepage design", "Internal review only"),
                CancellationToken.None);
            Assert.NotNull(deliverable);
            Assert.Equal("draft", deliverable!.Status);
            Assert.Equal("Internal review only", deliverable.InternalNotes);

            await using var pdf = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.7\nprivate sample"));
            var version = await service.UploadVersionAsync(workspaceId, deliverable.Id, pdf,
                "homepage.pdf", "application/pdf", CancellationToken.None);
            Assert.NotNull(version);
            Assert.Equal(1, version!.VersionNumber);
            Assert.Equal("draft", (await service.GetAsync(workspaceId, deliverable.Id, CancellationToken.None))!.Status);

            Assert.True(await service.SubmitAsync(workspaceId, deliverable.Id, CancellationToken.None));
            Assert.True(await service.PublishAsync(workspaceId, deliverable.Id, CancellationToken.None));
            var published = await service.GetAsync(workspaceId, deliverable.Id, CancellationToken.None);
            Assert.Equal("published", published!.Status);
            Assert.NotNull(published.PublishedAtUtc);
            var versions = await service.ListVersionsAsync(workspaceId, deliverable.Id, CancellationToken.None);
            Assert.NotNull(versions);
            Assert.NotNull(Assert.Single(versions!).PublishedAtUtc);

            var download = await service.DownloadVersionAsync(workspaceId, deliverable.Id, version.Id, CancellationToken.None);
            Assert.NotNull(download);
            await using var content = new MemoryStream();
            await download!.Content.CopyToAsync(content);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(content.ToArray()));
            await download.Content.DisposeAsync();
        }
        finally
        {
            await db.DisposeAsync();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task CreateDeliverable_RequiresActiveClientProjectGrant()
    {
        var (db, workspaceId, ownerId, clientId, projectId) = await SeedAsync();
        try
        {
            var grant = await db.ClientProjectAccesses.SingleAsync();
            grant.IsActive = false;
            grant.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            var root = Path.Combine(Path.GetTempPath(), "taskflow-deliverable-tests", Guid.NewGuid().ToString("N"));
            var service = new DeliverableService(db, new TestCurrentUser(ownerId, workspaceId),
                new LocalPrivateFileStorage(root, null));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateAsync(
                workspaceId, clientId, new CreateDeliverableRequest(projectId, "Design", null, null), CancellationToken.None));
            Assert.Empty(await db.Deliverables.ToListAsync());
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
        finally { await db.DisposeAsync(); }
    }

    [Fact]
    public async Task UploadVersion_RejectsMismatchedFileSignature()
    {
        var (db, workspaceId, ownerId, clientId, projectId) = await SeedAsync();
        var root = Path.Combine(Path.GetTempPath(), "taskflow-deliverable-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalPrivateFileStorage(root, null);
            var service = new DeliverableService(db, new TestCurrentUser(ownerId, workspaceId), storage);
            var deliverable = await service.CreateAsync(workspaceId, clientId,
                new CreateDeliverableRequest(projectId, "Design", null, null), CancellationToken.None);
            await using var fakePdf = new MemoryStream(Encoding.ASCII.GetBytes("not really a PDF"));
            await Assert.ThrowsAsync<ArgumentException>(() => service.UploadVersionAsync(
                workspaceId, deliverable!.Id, fakePdf, "fake.pdf", "application/pdf", CancellationToken.None));
            Assert.Empty(await db.DeliverableVersions.ToListAsync());
            Assert.Empty(Directory.GetFiles(root));
        }
        finally
        {
            await db.DisposeAsync();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Publish_RequiresWorkspaceOwnerOrAdmin()
    {
        var (db, workspaceId, ownerId, clientId, projectId) = await SeedAsync();
        var root = Path.Combine(Path.GetTempPath(), "taskflow-deliverable-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var ownerService = new DeliverableService(db, new TestCurrentUser(ownerId, workspaceId),
                new LocalPrivateFileStorage(root, null));
            var deliverable = await ownerService.CreateAsync(workspaceId, clientId,
                new CreateDeliverableRequest(projectId, "Design", null, null), CancellationToken.None);
            var memberId = Guid.NewGuid();
            db.WorkspaceMembers.Add(new TaskFlow.Api.Modules.Workspaces.Entities.WorkspaceMember
            { WorkspaceId = workspaceId, UserId = memberId, Role = "Member" });
            await db.SaveChangesAsync();

            var memberService = new DeliverableService(db, new TestCurrentUser(memberId, workspaceId),
                new LocalPrivateFileStorage(root, null));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                memberService.PublishAsync(workspaceId, deliverable!.Id, CancellationToken.None));
            Assert.Equal("draft", (await ownerService.GetAsync(workspaceId, deliverable!.Id, CancellationToken.None))!.Status);
        }
        finally
        {
            await db.DisposeAsync();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task UploadVersion_RejectsUnsupportedExtensionBeforeWritingStorage()
    {
        var (db, workspaceId, ownerId, clientId, projectId) = await SeedAsync();
        var root = Path.Combine(Path.GetTempPath(), "taskflow-deliverable-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalPrivateFileStorage(root, null);
            var service = new DeliverableService(db, new TestCurrentUser(ownerId, workspaceId), storage);
            var deliverable = await service.CreateAsync(workspaceId, clientId,
                new CreateDeliverableRequest(projectId, "Design", null, null), CancellationToken.None);
            await using var content = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.7\\nsample"));
            await Assert.ThrowsAsync<ArgumentException>(() => service.UploadVersionAsync(
                workspaceId, deliverable!.Id, content, "design.webp", "image/webp", CancellationToken.None));
            Assert.Empty(await db.DeliverableVersions.ToListAsync());
            Assert.Empty(Directory.GetFiles(root));
        }
        finally
        {
            await db.DisposeAsync();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
