using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.ClientPortal.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.ClientPortal;

public sealed class ClientPortalServiceTests
{
    private sealed class FakeStorage(byte[] bytes) : IPrivateFileStorage
    {
        public Task<StoredPrivateFile> SaveAsync(Stream source, long maxBytes, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken) =>
            Task.FromResult<Stream?>(new MemoryStream(bytes, writable: false));
        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task ClientUser_SeesOnlyGrantedProjectAndPublishedDeliverablesWithoutInternalNotes()
    {
        await using var db = CreateDb();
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
            WorkspaceId = workspace.Id, Name = "Website", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var deliverable = new TaskFlow.Api.Modules.Deliverables.Entities.Deliverable
        {
            ClientId = client.Id, ProjectId = project.Id, Title = "Homepage",
            Description = "Approved homepage", InternalNotes = "NEVER SHOW THIS TO CLIENT",
            Status = "published", CreatedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow, PublishedAtUtc = DateTime.UtcNow
        };
        var version = new TaskFlow.Api.Modules.Deliverables.Entities.DeliverableVersion
        {
            DeliverableId = deliverable.Id, VersionNumber = 1, StorageKey = Guid.NewGuid().ToString("N"),
            OriginalFileName = "homepage.pdf", ContentType = "application/pdf", SizeBytes = 10,
            Sha256 = new string('A', 64), UploadedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow,
            PublishedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Clients.Add(client);
        db.Projects.Add(project);
        db.ClientUsers.Add(new TaskFlow.Api.Modules.Clients.Entities.ClientUser
        { ClientId = client.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true });
        db.ClientProjectAccesses.Add(new TaskFlow.Api.Modules.Clients.Entities.ClientProjectAccess
        { ClientId = client.Id, ProjectId = project.Id, GrantedByUserId = ownerId, GrantedAtUtc = DateTime.UtcNow });
        db.Deliverables.Add(deliverable);
        db.DeliverableVersions.Add(version);
        await db.SaveChangesAsync();

        var service = new ClientPortalService(db, new TestCurrentUser(userId, null),
            new FakeStorage(System.Text.Encoding.ASCII.GetBytes("pdf-content")));
        var projects = await service.ListProjectsAsync(client.Id, CancellationToken.None);
        Assert.Single(projects!);
        Assert.Equal(1, projects![0].PublishedDeliverableCount);

        var deliverables = await service.ListDeliverablesAsync(client.Id, project.Id, CancellationToken.None);
        var visible = Assert.Single(deliverables!);
        Assert.Equal("Homepage", visible.Title);
        Assert.DoesNotContain(typeof(TaskFlow.Api.Modules.ClientPortal.DTOs.ClientPortalDeliverableResponse).GetProperties(),
            property => property.Name == "InternalNotes");

        var download = await service.DownloadVersionAsync(client.Id, project.Id, deliverable.Id, version.Id, CancellationToken.None);
        Assert.NotNull(download);
        await using var content = new MemoryStream();
        await download!.Content.CopyToAsync(content);
        Assert.Equal("pdf-content", System.Text.Encoding.ASCII.GetString(content.ToArray()));
        await download.Content.DisposeAsync();
    }

    [Fact]
    public async Task ClientPortalChangeRequests_ReturnOnlySafeFieldsForPublishedGrantedDeliverables()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var workspace = new TaskFlow.Api.Modules.Workspaces.Entities.Workspace
        {
            Name = "Team", Slug = Guid.NewGuid().ToString("N"), OwnerUserId = ownerId,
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
            WorkspaceId = workspace.Id, Name = "Website", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var deliverable = new TaskFlow.Api.Modules.Deliverables.Entities.Deliverable
        {
            ClientId = client.Id, ProjectId = project.Id, Title = "Homepage",
            Status = "published", CreatedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow, PublishedAtUtc = DateTime.UtcNow
        };
        var version = new TaskFlow.Api.Modules.Deliverables.Entities.DeliverableVersion
        {
            DeliverableId = deliverable.Id, VersionNumber = 1, StorageKey = Guid.NewGuid().ToString("N"),
            OriginalFileName = "homepage.pdf", ContentType = "application/pdf", SizeBytes = 10,
            Sha256 = new string('A', 64), UploadedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow,
            PublishedAtUtc = DateTime.UtcNow
        };
        var unpublishedVersion = new TaskFlow.Api.Modules.Deliverables.Entities.DeliverableVersion
        {
            DeliverableId = deliverable.Id, VersionNumber = 2, StorageKey = Guid.NewGuid().ToString("N"),
            OriginalFileName = "draft-homepage.pdf", ContentType = "application/pdf", SizeBytes = 10,
            Sha256 = new string('B', 64), UploadedByUserId = ownerId, CreatedAtUtc = DateTime.UtcNow
        };
        var changeRequest = new TaskFlow.Api.Modules.Deliverables.Entities.ChangeRequest
        {
            DeliverableVersionId = version.Id, CreatedByUserId = userId,
            Description = "Please adjust the footer.", Status = "open", CreatedAtUtc = DateTime.UtcNow
        };
        var unpublishedChangeRequest = new TaskFlow.Api.Modules.Deliverables.Entities.ChangeRequest
        {
            DeliverableVersionId = unpublishedVersion.Id, CreatedByUserId = userId,
            Description = "This request belongs to an unpublished version.", Status = "open",
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Clients.Add(client);
        db.Projects.Add(project);
        db.ClientUsers.Add(new TaskFlow.Api.Modules.Clients.Entities.ClientUser
        { ClientId = client.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true });
        db.ClientProjectAccesses.Add(new TaskFlow.Api.Modules.Clients.Entities.ClientProjectAccess
        { ClientId = client.Id, ProjectId = project.Id, GrantedByUserId = ownerId, GrantedAtUtc = DateTime.UtcNow });
        db.Deliverables.Add(deliverable);
        db.DeliverableVersions.AddRange(version, unpublishedVersion);
        db.ChangeRequests.AddRange(changeRequest, unpublishedChangeRequest);
        await db.SaveChangesAsync();

        var service = new ClientPortalService(db, new TestCurrentUser(userId, null), new FakeStorage([]));
        var result = await service.ListChangeRequestsAsync(client.Id, project.Id, deliverable.Id, CancellationToken.None);

        var visible = Assert.Single(result!);
        Assert.Equal("Please adjust the footer.", visible.Description);
        Assert.Equal("open", visible.Status);
        Assert.DoesNotContain(result!, item => item.Description.Contains("unpublished", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(typeof(TaskFlow.Api.Modules.ClientPortal.DTOs.ClientPortalChangeRequestResponse).GetProperties(),
            property => property.Name == "CreatedByUserId");
    }

    [Fact]
    public async Task RevokedClientProjectGrant_RemovesPortalAccessImmediately()
    {
        await using var db = CreateDb();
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
            WorkspaceId = workspace.Id, Name = "Website", CreatedByUserId = ownerId,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Workspaces.Add(workspace);
        db.Clients.Add(client);
        db.Projects.Add(project);
        db.ClientUsers.Add(new TaskFlow.Api.Modules.Clients.Entities.ClientUser
        { ClientId = client.Id, UserId = userId, LinkedAtUtc = DateTime.UtcNow, IsActive = true });
        var grant = new TaskFlow.Api.Modules.Clients.Entities.ClientProjectAccess
        { ClientId = client.Id, ProjectId = project.Id, GrantedByUserId = ownerId, GrantedAtUtc = DateTime.UtcNow };
        db.ClientProjectAccesses.Add(grant);
        await db.SaveChangesAsync();

        var service = new ClientPortalService(db, new TestCurrentUser(userId, null), new FakeStorage([]));
        var before = await service.ListProjectsAsync(client.Id, CancellationToken.None);
        Assert.Single(before!);
        grant.IsActive = false;
        grant.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var after = await service.ListProjectsAsync(client.Id, CancellationToken.None);
        Assert.Empty(after!);
        Assert.Null(await service.GetProjectAsync(client.Id, project.Id, CancellationToken.None));
    }

    [Fact]
    public async Task UserWithoutActiveClientMapping_CannotEnumerateClientProjects()
    {
        await using var db = CreateDb();
        var service = new ClientPortalService(db, new TestCurrentUser(Guid.NewGuid(), null), new FakeStorage([]));
        Assert.Null(await service.ListProjectsAsync(Guid.NewGuid(), CancellationToken.None));
    }
}
