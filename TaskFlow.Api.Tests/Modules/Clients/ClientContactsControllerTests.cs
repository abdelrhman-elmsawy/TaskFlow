using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Workspaces.Entities;
using TaskFlow.Api.Modules.Clients.Controllers;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientContactsControllerTests
{
    private static ClientContactsController CreateController(RecordingContactService service, TestCurrentUser user)
    {
        var db = new TaskFlowDbContext(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        if (user.UserId is Guid userId && user.WorkspaceId is Guid workspaceId)
        {
            db.Workspaces.Add(new Workspace
            {
                Id = workspaceId, Name = "Team", Slug = Guid.NewGuid().ToString("N"),
                OwnerUserId = userId, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
            });
            db.WorkspaceMembers.Add(new WorkspaceMember
            { WorkspaceId = workspaceId, UserId = userId, Role = "Owner" });
            db.SaveChanges();
        }
        return new ClientContactsController(service, user, db);
    }

    [Fact]
    public async Task List_RejectsCallerWhoHasWorkspaceClaimButNoMembership()
    {
        await using var db = new TaskFlowDbContext(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var service = new RecordingContactService();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientContactsController(service,
            new TestCurrentUser(Guid.NewGuid(), workspaceId), db);

        var result = await controller.List(workspaceId, Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Equal(0, service.Calls);
    }

    private sealed class RecordingContactService : IClientContactService
    {
        public bool ReturnMissing { get; set; }
        public bool ThrowDuplicate { get; set; }
        public int Calls { get; private set; }

        public Task<IReadOnlyList<ClientContactResponse>?> ListAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult<IReadOnlyList<ClientContactResponse>?>(ReturnMissing ? null : Array.Empty<ClientContactResponse>());
        }

        public Task<ClientContactResponse?> CreateAsync(Guid workspaceId, Guid clientId, CreateClientContactRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            if (ThrowDuplicate) throw new InvalidOperationException("A contact with this email already exists.");
            return Task.FromResult<ClientContactResponse?>(ReturnMissing ? null : Response(clientId));
        }

        public Task<ClientContactResponse?> UpdateAsync(Guid workspaceId, Guid clientId, Guid contactId, UpdateClientContactRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            if (ThrowDuplicate) throw new InvalidOperationException("A contact with this email already exists.");
            return Task.FromResult<ClientContactResponse?>(ReturnMissing ? null : Response(clientId, contactId));
        }

        public Task<bool> DeleteAsync(Guid workspaceId, Guid clientId, Guid contactId, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(!ReturnMissing);
        }

        private static ClientContactResponse Response(Guid clientId, Guid? id = null) =>
            new(id ?? Guid.NewGuid(), clientId, "Contact", "contact@example.com", null, null, false,
                DateTime.UtcNow, DateTime.UtcNow);
    }

    [Fact]
    public async Task List_RejectsWorkspaceMismatchWithoutCallingService()
    {
        var service = new RecordingContactService();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));

        var result = await controller.List(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Equal(0, service.Calls);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task List_RejectsUnauthenticatedOrMissingUserWithoutCallingService(bool authenticated, bool includeUserId)
    {
        var service = new RecordingContactService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(includeUserId ? Guid.NewGuid() : null, workspaceId, authenticated));

        var result = await controller.List(workspaceId, Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Equal(0, service.Calls);
    }

    [Fact]
    public async Task List_ReturnsNotFoundWhenClientDoesNotExist()
    {
        var service = new RecordingContactService { ReturnMissing = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.Equal(1, service.Calls);
    }

    [Fact]
    public async Task Create_MapsDuplicateContactToConflict()
    {
        var service = new RecordingContactService { ThrowDuplicate = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Create(workspaceId, Guid.NewGuid(),
            new CreateClientContactRequest("Contact", "contact@example.com", null, null), CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.NotNull(conflict.Value);
        Assert.Equal(1, service.Calls);
    }

    [Fact]
    public async Task Update_ReturnsNotFoundWhenContactDoesNotBelongToClient()
    {
        var service = new RecordingContactService { ReturnMissing = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Update(workspaceId, Guid.NewGuid(), Guid.NewGuid(),
            new UpdateClientContactRequest("Contact", "contact@example.com", null, null), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.Equal(1, service.Calls);
    }

    [Fact]
    public async Task Delete_ReturnsNoContentWhenContactIsDeleted()
    {
        var service = new RecordingContactService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Delete(workspaceId, Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(1, service.Calls);
    }

    [Fact]
    public async Task Delete_ReturnsNotFoundWhenContactDoesNotExist()
    {
        var service = new RecordingContactService { ReturnMissing = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Delete(workspaceId, Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.Equal(1, service.Calls);
    }
}
