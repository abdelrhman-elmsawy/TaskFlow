using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientActivityServiceTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static Client NewClient(Guid workspaceId) => new()
    {
        WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
        Company = "Example", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
        CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
    };

    [Fact]
    public async Task AddAsync_UsesAuthenticatedActorAndWaitsForOwningUnitOfWorkToSave()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var before = DateTime.UtcNow;
        await new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId))
            .AddAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None);

        Assert.Empty(await db.ClientActivityEvents.AsNoTracking().ToListAsync());
        Assert.Single(db.ChangeTracker.Entries<ClientActivityEvent>().Where(x => x.State == EntityState.Added));
        await db.SaveChangesAsync();

        var entry = await db.ClientActivityEvents.AsNoTracking().SingleAsync();
        Assert.Equal(workspaceId, entry.WorkspaceId);
        Assert.Equal(client.Id, entry.ClientId);
        Assert.Equal(actorId, entry.ActorUserId);
        Assert.Equal("ClientUpdated", entry.Action);
        Assert.True(entry.OccurredAtUtc >= before && entry.OccurredAtUtc <= DateTime.UtcNow);
        Assert.Contains("client-module", entry.MetadataJson);
        Assert.DoesNotContain("client@example.com", entry.MetadataJson);
    }

    [Fact]
    public async Task AddAsync_RejectsUnauthenticatedOrCrossWorkspaceActor()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ClientActivityService(db, new TestCurrentUser(null, workspaceId, false))
                .AddAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ClientActivityService(db, new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()))
                .AddAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None));
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

    [Fact]
    public async Task AddAsync_RejectsClientFromAnotherWorkspaceAndUnknownActions()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(Guid.NewGuid());
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var service = new ClientActivityService(db, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddAsync(workspaceId, client.Id, "ClientUpdated", CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AddAsync(workspaceId, client.Id, "SecretChanged", CancellationToken.None));
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

    [Fact]
    public async Task AddAsync_AcceptsNewClientTrackedInTheSameUnitOfWork()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);

        await new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId))
            .AddAsync(workspaceId, client.Id, "ClientCreated", CancellationToken.None);

        Assert.Equal(EntityState.Added, db.Entry(client).State);
        Assert.Single(db.ChangeTracker.Entries<ClientActivityEvent>()
            .Where(x => x.State == EntityState.Added));

        await db.SaveChangesAsync();

        Assert.True(await db.Clients.AnyAsync(x => x.Id == client.Id && x.WorkspaceId == workspaceId));
        var activity = await db.ClientActivityEvents.AsNoTracking().SingleAsync();
        Assert.Equal(client.Id, activity.ClientId);
        Assert.Equal(actorId, activity.ActorUserId);
        Assert.Equal("ClientCreated", activity.Action);
    }


    [Theory]
    [InlineData("ClientCreated")]
    [InlineData("ClientUpdated")]
    [InlineData("ClientArchived")]
    [InlineData("ClientRestored")]
    [InlineData("ContactCreated")]
    [InlineData("ContactUpdated")]
    [InlineData("ContactDeleted")]
    public async Task AddAsync_AcceptsEveryPersistedActivityAction(string action)
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        await new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId))
            .AddAsync(workspaceId, client.Id, action, CancellationToken.None);

        var activity = Assert.Single(db.ChangeTracker.Entries<ClientActivityEvent>()
            .Where(x => x.State == EntityState.Added));
        Assert.Equal(action, activity.Entity.Action);
        Assert.Equal(actorId, activity.Entity.ActorUserId);
    }

    [Theory]
    [InlineData("clientcreated")]
    [InlineData("ClientCreated ")]
    [InlineData("ProjectUpdated")]
    [InlineData("")]
    public async Task AddAsync_RejectsActionsOutsideTheExactAllowList(string action)
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var service = new ClientActivityService(db, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AddAsync(workspaceId, client.Id, action, CancellationToken.None));

        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

}
