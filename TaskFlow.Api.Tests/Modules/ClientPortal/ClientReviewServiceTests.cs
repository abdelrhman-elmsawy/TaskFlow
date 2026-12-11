using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Tests.Modules.Clients;
using TaskFlow.Api.Modules.ClientPortal.DTOs;
using TaskFlow.Api.Modules.ClientPortal.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.ClientPortal;

public sealed class ClientReviewServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<(TaskFlowDbContext Db, Guid UserId, Guid ClientId, Guid ProjectId, Guid DeliverableId, Guid VersionId)> SeedAsync()
    {
        var db = CreateDb();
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
        return (db, userId, client.Id, project.Id, deliverable.Id, version.Id);
    }

    [Fact]
    public async Task ChangesRequested_CreatesChangeRequestAndIsIdempotent()
    {
        var (db, userId, clientId, projectId, deliverableId, versionId) = await SeedAsync();
        try
        {
            var service = new ClientReviewService(db, new TestCurrentUser(userId, null));
            var request = new SubmitClientReviewRequest(versionId, "changes-requested",
                "Please adjust the hero image.", "review-key-0001");
            var first = await service.SubmitAsync(clientId, projectId, deliverableId, request, CancellationToken.None);
            var retry = await service.SubmitAsync(clientId, projectId, deliverableId, request, CancellationToken.None);

            Assert.NotNull(first);
            Assert.Equal(first!.Id, retry!.Id);
            Assert.Equal("changes-requested", (await db.Deliverables.SingleAsync()).Status);
            Assert.Single(await db.DeliverableReviews.ToListAsync());
            Assert.Equal("open", (await db.ChangeRequests.SingleAsync()).Status);
            Assert.Equal("DeliverableChangesRequested", (await db.ClientActivityEvents.SingleAsync()).Action);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.SubmitAsync(
                clientId, projectId, deliverableId,
                request with { Decision = "approved" }, CancellationToken.None));
        }
        finally { await db.DisposeAsync(); }
    }

    [Fact]
    public async Task ChangesRequested_RequiresAComment()
    {
        var (db, userId, clientId, projectId, deliverableId, versionId) = await SeedAsync();
        try
        {
            var service = new ClientReviewService(db, new TestCurrentUser(userId, null));
            await Assert.ThrowsAsync<ArgumentException>(() => service.SubmitAsync(
                clientId, projectId, deliverableId,
                new SubmitClientReviewRequest(versionId, "changes-requested", " ", "review-key-0002"),
                CancellationToken.None));
            Assert.Empty(await db.DeliverableReviews.ToListAsync());
        }
        finally { await db.DisposeAsync(); }
    }

    [Fact]
    public async Task RevokedClientProjectGrant_CannotSubmitReview()
    {
        var (db, userId, clientId, projectId, deliverableId, versionId) = await SeedAsync();
        try
        {
            var grant = await db.ClientProjectAccesses.SingleAsync();
            grant.IsActive = false;
            grant.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            var service = new ClientReviewService(db, new TestCurrentUser(userId, null));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SubmitAsync(
                clientId, projectId, deliverableId,
                new SubmitClientReviewRequest(versionId, "approved", null, "review-key-0003"),
                CancellationToken.None));
            Assert.Empty(await db.DeliverableReviews.ToListAsync());
        }
        finally { await db.DisposeAsync(); }
    }
}
