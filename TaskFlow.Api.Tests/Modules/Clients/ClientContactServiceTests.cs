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
}
