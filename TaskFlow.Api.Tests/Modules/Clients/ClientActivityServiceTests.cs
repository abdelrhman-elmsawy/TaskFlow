using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientActivityServiceTests
{
    private sealed class CurrentUser(Guid? userId, Guid? workspaceId, bool authenticated) : ICurrentUserService
    {
        public Guid? UserId { get; } = userId;
        public Guid? WorkspaceId { get; } = workspaceId;
        public bool IsAuthenticated { get; } = authenticated;
    }

    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static Client NewClient(Guid workspaceId) => new()
    {
        WorkspaceId = workspaceId,
        CreatedByUserId = Guid.NewGuid(),
        Name = "Client",
        Company = "Example",
        Email = "client@example.com",
        NormalizedEmail = "CLIENT@EXAMPLE.COM",
        CreatedAtUtc = DateTime.UtcNow,
        UpdatedAtUtc = DateTime.UtcNow
    };

    [Fact]
    public async Task RecordAsync_UsesAuthenticatedActorAndPersistsUtcEventWithoutSubmittedData()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var before = DateTime.UtcNow;
        await new ClientActivityService(db, new CurrentUser(actorId, workspaceId, true))
            .RecordAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None);
        var entry = await db.ClientActivityEvents.SingleAsync();

        Assert.Equal(workspaceId, entry.WorkspaceId);
        Assert.Equal(client.Id, entry.ClientId);
        Assert.Equal(actorId, entry.ActorUserId);
        Assert.Equal("ClientUpdated", entry.Action);
        Assert.True(entry.OccurredAtUtc >= before && entry.OccurredAtUtc <= DateTime.UtcNow);
        Assert.Contains("client-module", entry.MetadataJson);
        Assert.DoesNotContain("client@example.com", entry.MetadataJson);
    }

    [Fact]
    public async Task RecordAsync_RejectsUnauthenticatedOrCrossWorkspaceActor()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ClientActivityService(db, new CurrentUser(null, workspaceId, false))
                .RecordAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ClientActivityService(db, new CurrentUser(Guid.NewGuid(), Guid.NewGuid(), true))
                .RecordAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None));
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

    [Fact]
    public async Task RecordAsync_RejectsClientFromAnotherWorkspaceAndUnknownActions()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(Guid.NewGuid());
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var service = new ClientActivityService(db, new CurrentUser(Guid.NewGuid(), workspaceId, true));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RecordAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.RecordAsync(workspaceId, client.Id, "SecretChanged", CancellationToken.None));
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }
}
