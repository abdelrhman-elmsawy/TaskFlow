using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientContactServiceTests
{
    private static TaskFlowDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TaskFlowDbContext(options);
    }

    private static Client NewClient(Guid workspaceId) => new()
    {
        WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(),
        Name = "Client One", Company = "Example Ltd", Email = "owner@example.com",
        NormalizedEmail = "OWNER@EXAMPLE.COM", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
    };

    [Fact]
    public async Task ListAsync_DoesNotReturnContactsForClientOutsideWorkspace()
    {
        await using var db = CreateDb();
        var clientWorkspaceId = Guid.NewGuid();
        var callerWorkspaceId = Guid.NewGuid();
        var client = NewClient(clientWorkspaceId);
        db.Clients.Add(client);
        db.Add(new ClientContact { ClientId = client.Id, Name = "Primary", Email = "primary@example.com",
            NormalizedEmail = "PRIMARY@EXAMPLE.COM", IsPrimary = true, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(), new TestCurrentUser(Guid.NewGuid(), callerWorkspaceId));
        var result = await service.ListAsync(callerWorkspaceId, client.Id, CancellationToken.None);
        Assert.Null(result);
    }

    [Fact]
    public async Task ListAsync_RejectsUnauthenticatedOrMismatchedWorkspaceActor()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var service = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId, authenticated: false));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.ListAsync(workspaceId, Guid.NewGuid(), CancellationToken.None));

        var mismatched = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            mismatched.ListAsync(workspaceId, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_MakesNewPrimaryAndClearsPreviousPrimary()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        db.Add(new ClientContact { ClientId = client.Id, Name = "Old Primary", Email = "old@example.com",
            NormalizedEmail = "OLD@EXAMPLE.COM", IsPrimary = true, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(), new TestCurrentUser(Guid.NewGuid(), workspaceId));
        var created = await service.CreateAsync(workspaceId, client.Id,
            new CreateClientContactRequest("New Primary", "new@example.com", null, "Director", true), CancellationToken.None);

        Assert.NotNull(created);
        Assert.True(created!.IsPrimary);
        Assert.Single(await db.Set<ClientContact>().Where(x => x.IsPrimary).ToListAsync());
        Assert.Equal("new@example.com", created.Email);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateNormalizedEmail()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        db.Add(new ClientContact { ClientId = client.Id, Name = "Existing", Email = "person@example.com",
            NormalizedEmail = "PERSON@EXAMPLE.COM", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(), new TestCurrentUser(Guid.NewGuid(), workspaceId));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(workspaceId, client.Id,
            new CreateClientContactRequest("Duplicate", "PERSON@example.com", null, null), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_PersistsContactAndAuditEventTogether()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var activity = new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId));
        var service = new ClientContactService(db, activity, new TestCurrentUser(actorId, workspaceId));

        var contact = await service.CreateAsync(workspaceId, client.Id,
            new CreateClientContactRequest("Contact", "contact@example.com", null, null), CancellationToken.None);
        var audit = await db.ClientActivityEvents.SingleAsync();

        Assert.NotNull(contact);
        Assert.Equal(client.Id, audit.ClientId);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("ContactCreated", audit.Action);
    }

    [Fact]
    public async Task ListAsync_OrdersPrimaryFirstThenByNameAndId()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        var primary = new ClientContact
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
            ClientId = client.Id, Name = "Zoe Primary", Email = "zoe@example.com",
            NormalizedEmail = "ZOE@EXAMPLE.COM", IsPrimary = true,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var alpha = new ClientContact
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            ClientId = client.Id, Name = "Alice", Email = "alice@example.com",
            NormalizedEmail = "ALICE@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var beta = new ClientContact
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            ClientId = client.Id, Name = "Bob", Email = "bob@example.com",
            NormalizedEmail = "BOB@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.AddRange(beta, primary, alpha);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await service.ListAsync(workspaceId, client.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(new[] { primary.Id, alpha.Id, beta.Id }, result!.Select(x => x.Id));
    }

    [Fact]
    public async Task ListAsync_ReturnsEmptyListForClientWithoutContacts()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await service.ListAsync(workspaceId, client.Id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result!);
    }


    [Fact]
    public async Task Mutations_StayScopedToTheClientAndWorkspace()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var otherWorkspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        var siblingClient = NewClient(workspaceId);
        var foreignClient = NewClient(otherWorkspaceId);
        var contact = new ClientContact
        {
            ClientId = client.Id, Name = "Contact", Email = "contact@example.com",
            NormalizedEmail = "CONTACT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.AddRange(client, siblingClient, foreignClient);
        db.Add(contact);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db,
            new NoOpClientActivityService(), new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var foreignCreate = await service.CreateAsync(otherWorkspaceId, foreignClient.Id,
            new CreateClientContactRequest("Foreign", "foreign@example.com", null, null), CancellationToken.None);
        var siblingUpdate = await service.UpdateAsync(workspaceId, siblingClient.Id, contact.Id,
            new UpdateClientContactRequest("Changed", "changed@example.com", null, null), CancellationToken.None);
        var siblingDelete = await service.DeleteAsync(workspaceId, siblingClient.Id, contact.Id, CancellationToken.None);

        Assert.Null(foreignCreate);
        Assert.Null(siblingUpdate);
        Assert.False(siblingDelete);

        var persisted = await db.Set<ClientContact>().SingleAsync();
        Assert.Equal(client.Id, persisted.ClientId);
        Assert.Equal("Contact", persisted.Name);
        Assert.Equal("CONTACT@EXAMPLE.COM", persisted.NormalizedEmail);
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

}
