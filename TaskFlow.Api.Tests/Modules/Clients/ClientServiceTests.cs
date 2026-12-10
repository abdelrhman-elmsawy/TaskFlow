using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientServiceTests
{
    private static TaskFlowDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new TaskFlowDbContext(options);
    }

    private static CreateClientRequest Request(string email = "client@example.com", string name = "Client One") =>
        new(name, "Example Ltd", email, "+201000000000", "Manager", null, "corporate");

    private static Client NewClient(Guid workspaceId, string name, DateTime createdAt) => new()
    {
        WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = name, Company = "Example Ltd",
        Email = $"{name.Replace(" ", "").ToLowerInvariant()}@example.com",
        NormalizedEmail = $"{name.Replace(" ", "").ToUpperInvariant()}@EXAMPLE.COM",
        CreatedAtUtc = createdAt, UpdatedAtUtc = createdAt
    };

    [Fact]
    public async Task ListAsync_UsesStableOrderingAndReturnsCorrectPageMetadata()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var first = NewClient(workspaceId, "First Client", createdAt);
        first.Id = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var second = NewClient(workspaceId, "Second Client", createdAt);
        second.Id = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var third = NewClient(workspaceId, "Third Client", createdAt);
        third.Id = Guid.Parse("00000000-0000-0000-0000-000000000003");
        db.Clients.AddRange(third, first, second);
        await db.SaveChangesAsync();

        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var firstPage = await service.ListAsync(workspaceId, null, "all", 1, 2, CancellationToken.None);
        var secondPage = await service.ListAsync(workspaceId, null, "all", 2, 2, CancellationToken.None);

        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(1, firstPage.Page);
        Assert.Equal(2, firstPage.PageSize);
        Assert.Equal(new[] { first.Id, second.Id }, firstPage.Items.Select(x => x.Id));
        Assert.Equal(3, secondPage.TotalCount);
        Assert.Equal(new[] { third.Id }, secondPage.Items.Select(x => x.Id));
    }

    [Fact]
    public async Task ListAsync_TrimsSearchAndMatchesNormalizedEmailCaseInsensitively()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId, "Email Match", DateTime.UtcNow);
        client.Email = "Person@Example.com";
        client.NormalizedEmail = "PERSON@EXAMPLE.COM";
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await service.ListAsync(workspaceId, "  person@example.COM  ", "all", 1, 10, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(client.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public async Task ListAsync_FiltersByWorkspaceAndSearch_AndBoundsPagination()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        db.Clients.AddRange(
            NewClient(workspaceId, "Alpha Client", DateTime.UtcNow.AddMinutes(-2)),
            NewClient(workspaceId, "Beta Client", DateTime.UtcNow.AddMinutes(-1)),
            NewClient(Guid.NewGuid(), "Alpha Other", DateTime.UtcNow));
        await db.SaveChangesAsync();

        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));
        var result = await service.ListAsync(workspaceId, "alpha", "all", 1, 100, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Single(result.Items);
        Assert.Equal("Alpha Client", result.Items[0].Name);
    }

    [Fact]
    public async Task ListAsync_RejectsInvalidPagingAndExcessiveSearch()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.ListAsync(workspaceId, null, "all", 0, 10, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.ListAsync(workspaceId, null, "all", 1, 101, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.ListAsync(workspaceId, null, "all", int.MaxValue, 100, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ListAsync(workspaceId, null, "deleted", 1, 10, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ListAsync(workspaceId, new string('x', 121), "all", 1, 10, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_NormalizesEmailAndRejectsDuplicateCaseInsensitively()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(actorId, workspaceId));
        var created = await service.CreateAsync(workspaceId, Request("  Client@Example.com  "), CancellationToken.None);

        Assert.Equal("Client@Example.com", created.Email);
        Assert.Equal("CLIENT@EXAMPLE.COM", (await db.Clients.SingleAsync()).NormalizedEmail);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(
            workspaceId, Request("client@example.com", "Another Client"), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_RejectsUnauthenticatedAndMismatchedWorkspaceActors()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();

        var unauthenticated = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId, authenticated: false));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            unauthenticated.CreateAsync(workspaceId, Request(), CancellationToken.None));

        var mismatched = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            mismatched.CreateAsync(workspaceId, Request(), CancellationToken.None));

        Assert.Empty(await db.Clients.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_PersistsClientAndAuditEventInSameUnitOfWork()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var service = new ClientService(db,
            new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId)), 
            new TestCurrentUser(actorId, workspaceId));

        var created = await service.CreateAsync(workspaceId, Request(), CancellationToken.None);
        var savedClient = await db.Clients.SingleAsync();
        var audit = await db.ClientActivityEvents.SingleAsync();

        Assert.Equal(created.Id, savedClient.Id);
        Assert.Equal(savedClient.Id, audit.ClientId);
        Assert.Equal(workspaceId, audit.WorkspaceId);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("ClientCreated", audit.Action);
    }

    [Fact]
    public async Task SetArchivedAsync_IsIdempotentAndAuditsOnlyStateChanges()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId, "Archive Client", DateTime.UtcNow);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var service = new ClientService(db,
            new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId)),
            new TestCurrentUser(actorId, workspaceId));

        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, true, CancellationToken.None));
        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, true, CancellationToken.None));
        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, false, CancellationToken.None));
        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, false, CancellationToken.None));

        var events = await db.ClientActivityEvents.OrderBy(x => x.Action).ToListAsync();
        Assert.Equal(2, events.Count);
        Assert.Contains(events, x => x.Action == "ClientArchived" && x.ActorUserId == actorId);
        Assert.Contains(events, x => x.Action == "ClientRestored" && x.ActorUserId == actorId);
    }

    [Fact]
    public async Task GetUpdateArchiveAndRestore_AreScopedToWorkspace()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId, "Original Client", DateTime.UtcNow);
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(actorId, workspaceId));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAsync(Guid.NewGuid(), client.Id, CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateAsync(Guid.NewGuid(), client.Id,
            new UpdateClientRequest("Changed", "Example Ltd", "changed@example.com", null, null, null), CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.SetArchivedAsync(Guid.NewGuid(), client.Id, true, CancellationToken.None));

        var updated = await service.UpdateAsync(workspaceId, client.Id,
            new UpdateClientRequest("Changed Client", "Example Ltd", "changed@example.com", null, null, null), CancellationToken.None);
        Assert.Equal("Changed Client", updated!.Name);
        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, true, CancellationToken.None));
        Assert.Equal("archived", (await db.Clients.SingleAsync()).Status);
        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, false, CancellationToken.None));
        Assert.Equal("active", (await db.Clients.SingleAsync()).Status);
    }

    [Fact]
    public async Task UpdateAsync_RejectsDuplicateEmailWithoutMutatingClientOrWritingAudit()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var original = NewClient(workspaceId, "Original Client", DateTime.UtcNow);
        var duplicate = NewClient(workspaceId, "Existing Client", DateTime.UtcNow.AddMinutes(-1));
        duplicate.Email = "taken@example.com";
        duplicate.NormalizedEmail = "TAKEN@EXAMPLE.COM";
        db.Clients.AddRange(original, duplicate);
        await db.SaveChangesAsync();

        var service = new ClientService(db,
            new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId)),
            new TestCurrentUser(actorId, workspaceId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(
            workspaceId, original.Id,
            new UpdateClientRequest("Changed Client", "Changed Ltd", "taken@example.com", null, null, null),
            CancellationToken.None));

        var unchanged = await db.Clients.SingleAsync(x => x.Id == original.Id);
        Assert.Equal("Original Client", unchanged.Name);
        Assert.Equal(original.Email, unchanged.Email);
        Assert.Equal(original.NormalizedEmail, unchanged.NormalizedEmail);
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_PersistsClientChangesAndAuditEventTogether()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId, "Original Client", DateTime.UtcNow);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var service = new ClientService(db,
            new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId)),
            new TestCurrentUser(actorId, workspaceId));

        var updated = await service.UpdateAsync(workspaceId, client.Id,
            new UpdateClientRequest("Updated Client", "Updated Ltd", "updated@example.com", "  ", "Director", null),
            CancellationToken.None);

        var saved = await db.Clients.SingleAsync(x => x.Id == client.Id);
        var audit = await db.ClientActivityEvents.SingleAsync();
        Assert.Equal("Updated Client", updated!.Name);
        Assert.Equal("UPDATED@EXAMPLE.COM", saved.NormalizedEmail);
        Assert.Null(saved.Phone);
        Assert.Equal("Director", saved.JobTitle);
        Assert.Equal(client.Id, audit.ClientId);
        Assert.Equal(workspaceId, audit.WorkspaceId);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("ClientUpdated", audit.Action);
    }


    [Fact]
    public async Task ListAsync_FiltersByStatusWithoutCrossingWorkspaceBoundaries()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var active = NewClient(workspaceId, "Active Client", DateTime.UtcNow);
        var invited = NewClient(workspaceId, "Invited Client", DateTime.UtcNow.AddMinutes(-1));
        invited.Status = "invited";
        var archived = NewClient(workspaceId, "Archived Client", DateTime.UtcNow.AddMinutes(-2));
        archived.Status = "archived";
        var foreign = NewClient(Guid.NewGuid(), "Foreign Invited Client", DateTime.UtcNow);
        foreign.Status = "invited";
        db.Clients.AddRange(active, invited, archived, foreign);
        await db.SaveChangesAsync();

        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var activeResult = await service.ListAsync(workspaceId, null, "active", 1, 10, CancellationToken.None);
        var invitedResult = await service.ListAsync(workspaceId, null, "invited", 1, 10, CancellationToken.None);
        var archivedResult = await service.ListAsync(workspaceId, null, "archived", 1, 10, CancellationToken.None);

        Assert.Equal(new[] { active.Id }, activeResult.Items.Select(x => x.Id));
        Assert.Equal(new[] { invited.Id }, invitedResult.Items.Select(x => x.Id));
        Assert.Equal(new[] { archived.Id }, archivedResult.Items.Select(x => x.Id));
        Assert.Equal(1, invitedResult.TotalCount);
    }

    [Fact]
    public async Task SetArchivedAsync_SetsAndClearsArchiveTimestampOnTransitions()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId, "Timestamp Client", DateTime.UtcNow);
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var service = new ClientService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, true, CancellationToken.None));
        var archivedAt = (await db.Clients.SingleAsync()).ArchivedAtUtc;
        Assert.NotNull(archivedAt);
        Assert.True(archivedAt <= DateTime.UtcNow);

        Assert.True(await service.SetArchivedAsync(workspaceId, client.Id, false, CancellationToken.None));
        var restored = await db.Clients.SingleAsync();
        Assert.Equal("active", restored.Status);
        Assert.Null(restored.ArchivedAtUtc);
    }

}
