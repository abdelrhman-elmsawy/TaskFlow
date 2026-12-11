using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientContactMutationTests
{
    private static TaskFlowDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new TaskFlowDbContext(options);
    }

    [Fact]
    public async Task CreateAndUpdate_RejectUnauthenticatedOrMismatchedWorkspaceActorsWithoutMutation()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var contact = new ClientContact
        {
            ClientId = client.Id, Name = "Existing", Email = "existing@example.com",
            NormalizedEmail = "EXISTING@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.Add(contact);
        await db.SaveChangesAsync();

        var unauthenticated = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId, authenticated: false));
        var mismatched = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => unauthenticated.CreateAsync(
            workspaceId, client.Id,
            new CreateClientContactRequest("New", "new@example.com", null, null), CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => unauthenticated.UpdateAsync(
            workspaceId, client.Id, contact.Id,
            new UpdateClientContactRequest("Changed", "changed@example.com", null, null), CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => mismatched.CreateAsync(
            workspaceId, client.Id,
            new CreateClientContactRequest("New", "new@example.com", null, null), CancellationToken.None));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => mismatched.UpdateAsync(
            workspaceId, client.Id, contact.Id,
            new UpdateClientContactRequest("Changed", "changed@example.com", null, null), CancellationToken.None));

        Assert.Single(await db.Set<ClientContact>().ToListAsync());
        var persisted = await db.Set<ClientContact>().SingleAsync();
        Assert.Equal("Existing", persisted.Name);
        Assert.Equal("EXISTING@EXAMPLE.COM", persisted.NormalizedEmail);
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_RejectsUnauthenticatedActor()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var service = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId, authenticated: false));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.DeleteAsync(workspaceId, Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_ChangesContactAndMaintainsSinglePrimary()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var first = new ClientContact
        {
            ClientId = client.Id, Name = "First", Email = "first@example.com",
            NormalizedEmail = "FIRST@EXAMPLE.COM", IsPrimary = true,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var second = new ClientContact
        {
            ClientId = client.Id, Name = "Second", Email = "second@example.com",
            NormalizedEmail = "SECOND@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.AddRange(first, second);
        await db.SaveChangesAsync();

        var updated = await new ClientContactService(db, new NoOpClientActivityService(), new TestCurrentUser(Guid.NewGuid(), workspaceId)).UpdateAsync(workspaceId, client.Id, second.Id,
            new UpdateClientContactRequest("Second Updated", "second.updated@example.com", null, "Director", true),
            CancellationToken.None);

        Assert.NotNull(updated);
        Assert.True(updated!.IsPrimary);
        Assert.False((await db.Set<ClientContact>().SingleAsync(x => x.Id == first.Id)).IsPrimary);
        Assert.Equal("SECOND.UPDATED@EXAMPLE.COM",
            (await db.Set<ClientContact>().SingleAsync(x => x.Id == second.Id)).NormalizedEmail);
        Assert.Single(await db.Set<ClientContact>().Where(x => x.IsPrimary).ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_PersistsContactMutationAndAuditEventTogether()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var contact = new ClientContact
        {
            ClientId = client.Id, Name = "Before", Email = "before@example.com",
            NormalizedEmail = "BEFORE@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.Add(contact);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db,
            new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId)),
            new TestCurrentUser(actorId, workspaceId));

        var updated = await service.UpdateAsync(workspaceId, client.Id, contact.Id,
            new UpdateClientContactRequest("After", "after@example.com", "01000000000", "Director"),
            CancellationToken.None);

        Assert.NotNull(updated);
        Assert.Equal("After", updated!.Name);
        var persisted = await db.Set<ClientContact>().SingleAsync();
        Assert.Equal("AFTER@EXAMPLE.COM", persisted.NormalizedEmail);
        var audit = await db.ClientActivityEvents.SingleAsync();
        Assert.Equal(client.Id, audit.ClientId);
        Assert.Equal(workspaceId, audit.WorkspaceId);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("ContactUpdated", audit.Action);
    }

    [Fact]
    public async Task DeleteAsync_PersistsContactDeletionAndAuditEventTogether()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var contact = new ClientContact
        {
            ClientId = client.Id, Name = "Contact", Email = "contact@example.com",
            NormalizedEmail = "CONTACT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.Add(contact);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db,
            new ClientActivityService(db, new TestCurrentUser(actorId, workspaceId)),
            new TestCurrentUser(actorId, workspaceId));

        Assert.True(await service.DeleteAsync(workspaceId, client.Id, contact.Id, CancellationToken.None));
        Assert.Empty(await db.Set<ClientContact>().ToListAsync());
        var audit = await db.ClientActivityEvents.SingleAsync();
        Assert.Equal(client.Id, audit.ClientId);
        Assert.Equal(workspaceId, audit.WorkspaceId);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("ContactDeleted", audit.Action);
    }

    [Fact]
    public async Task DeleteAsync_IsWorkspaceScoped()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var contact = new ClientContact
        {
            ClientId = client.Id, Name = "Contact", Email = "contact@example.com",
            NormalizedEmail = "CONTACT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.Add(contact);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(), new TestCurrentUser(Guid.NewGuid(), workspaceId));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.DeleteAsync(Guid.NewGuid(), client.Id, contact.Id, CancellationToken.None));
        Assert.True(await service.DeleteAsync(workspaceId, client.Id, contact.Id, CancellationToken.None));
        Assert.Empty(await db.Set<ClientContact>().ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_RejectsDuplicateNormalizedEmailWithoutMutatingEitherContact()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var first = new ClientContact
        {
            ClientId = client.Id, Name = "First", Email = "first@example.com",
            NormalizedEmail = "FIRST@EXAMPLE.COM", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        var second = new ClientContact
        {
            ClientId = client.Id, Name = "Second", Email = "second@example.com",
            NormalizedEmail = "SECOND@EXAMPLE.COM", CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        db.AddRange(first, second);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(
            workspaceId, client.Id, second.Id,
            new UpdateClientContactRequest("Changed", " FIRST@example.com ", null, null),
            CancellationToken.None));

        Assert.Equal("Second", (await db.Set<ClientContact>().SingleAsync(x => x.Id == second.Id)).Name);
        Assert.Equal("SECOND@EXAMPLE.COM",
            (await db.Set<ClientContact>().SingleAsync(x => x.Id == second.Id)).NormalizedEmail);
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseForUnknownContactWithoutWritingAudit()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
            Company = "Company", Email = "client@example.com", NormalizedEmail = "CLIENT@EXAMPLE.COM",
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Clients.Add(client);
        await db.SaveChangesAsync();

        var service = new ClientContactService(db, new NoOpClientActivityService(),
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var deleted = await service.DeleteAsync(workspaceId, client.Id, Guid.NewGuid(), CancellationToken.None);

        Assert.False(deleted);
        Assert.Empty(await db.ClientActivityEvents.ToListAsync());
    }

}
