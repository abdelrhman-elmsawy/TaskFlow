using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Workspaces.Entities;
using TaskFlow.Api.Modules.Clients.Controllers;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientsControllerTests
{
    private static ClientsController CreateController(RecordingClientService service, TestCurrentUser user)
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
        return new ClientsController(service, user, db);
    }

    [Fact]
    public async Task List_RejectsCallerWhoHasWorkspaceClaimButNoMembership()
    {
        await using var db = new TaskFlowDbContext(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientsController(service,
            new TestCurrentUser(Guid.NewGuid(), workspaceId), db);

        var result = await controller.List(workspaceId, null);

        Assert.IsType<ForbidResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }

    private sealed class RecordingClientService : IClientService
    {
        public int ListCalls { get; private set; }
        public Guid WorkspaceId { get; private set; }
        public string? Search { get; private set; }
        public string? Status { get; private set; }
        public int Page { get; private set; }
        public int PageSize { get; private set; }
        public bool ReturnMissing { get; set; }
        public bool ThrowConflict { get; set; }
        public bool ArchivedResult { get; set; } = true;
        public int GetCalls { get; private set; }
        public int CreateCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int ArchiveCalls { get; private set; }

        public Task<ClientListResponse> ListAsync(Guid workspaceId, string? search, string? status,
            int page, int pageSize, CancellationToken cancellationToken)
        {
            ListCalls++;
            WorkspaceId = workspaceId;
            Search = search;
            Status = status;
            Page = page;
            PageSize = pageSize;
            return Task.FromResult(new ClientListResponse(Array.Empty<ClientResponse>(), page, pageSize, 0));
        }

        public Task<ClientResponse?> GetAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
        {
            GetCalls++;
            return Task.FromResult<ClientResponse?>(ReturnMissing ? null : Response(clientId));
        }
        public Task<ClientResponse> CreateAsync(Guid workspaceId, CreateClientRequest request, CancellationToken cancellationToken)
        {
            CreateCalls++;
            if (ThrowConflict) throw new InvalidOperationException("Duplicate client email.");
            return Task.FromResult(Response(Guid.NewGuid()));
        }
        public Task<ClientResponse?> UpdateAsync(Guid workspaceId, Guid clientId, UpdateClientRequest request, CancellationToken cancellationToken)
        {
            UpdateCalls++;
            if (ThrowConflict) throw new InvalidOperationException("Duplicate client email.");
            return Task.FromResult<ClientResponse?>(ReturnMissing ? null : Response(clientId));
        }
        public Task<bool> SetArchivedAsync(Guid workspaceId, Guid clientId, bool archived, CancellationToken cancellationToken)
        {
            ArchiveCalls++;
            return Task.FromResult(ArchivedResult);
        }

        private static ClientResponse Response(Guid id) =>
            new(id, "Client", "Company", "client@example.com", null, null, null, "corporate",
                "active", DateTime.UtcNow, DateTime.UtcNow, null);
    }

    [Fact]
    public async Task Get_ReturnsNotFoundWhenClientDoesNotExist()
    {
        var service = new RecordingClientService { ReturnMissing = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Get(workspaceId, Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
        Assert.Equal(1, service.GetCalls);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtActionForNewClient()
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Create(workspaceId,
            new CreateClientRequest("Client", "Company", "client@example.com", null, null, null),
            CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(1, service.CreateCalls);
    }

    [Fact]
    public async Task Create_MapsDuplicateClientToConflict()
    {
        var service = new RecordingClientService { ThrowConflict = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Create(workspaceId,
            new CreateClientRequest("Client", "Company", "client@example.com", null, null, null),
            CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(1, service.CreateCalls);
    }

    [Fact]
    public async Task Update_MapsDuplicateClientToConflict()
    {
        var service = new RecordingClientService { ThrowConflict = true };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Update(workspaceId, Guid.NewGuid(),
            new UpdateClientRequest("Client", "Company", "client@example.com", null, null, null),
            CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(1, service.UpdateCalls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Archive_MapsServiceOutcome(bool archived)
    {
        var service = new RecordingClientService { ArchivedResult = archived };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Archive(workspaceId, Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(archived ? typeof(NoContentResult) : typeof(NotFoundResult), result.GetType());
        Assert.Equal(1, service.ArchiveCalls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Restore_MapsServiceOutcome(bool restored)
    {
        var service = new RecordingClientService { ArchivedResult = restored };
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.Restore(workspaceId, Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(restored ? typeof(NoContentResult) : typeof(NotFoundResult), result.GetType());
        Assert.Equal(1, service.ArchiveCalls);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task List_RejectsUnauthenticatedOrMissingUserWithoutCallingService(bool authenticated, bool includeUserId)
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(includeUserId ? Guid.NewGuid() : null, workspaceId, authenticated));

        var result = await controller.List(workspaceId, null);

        Assert.IsType<ForbidResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }

    [Fact]
    public async Task List_ReturnsForbidWhenWorkspaceClaimDoesNotMatchRoute()
    {
        var service = new RecordingClientService();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));

        var result = await controller.List(Guid.NewGuid(), null);

        Assert.IsType<ForbidResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }

    [Theory]
    [InlineData("deleted", 1, 10, null)]
    [InlineData("all", 0, 10, null)]
    [InlineData("active", 1, 0, null)]
    [InlineData("all", 1, 101, null)]
    [InlineData("all", 2147483647, 100, null)]
    public async Task List_RejectsInvalidQueryBeforeCallingService(
        string status, int page, int pageSize, string? search)
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, search, status, page, pageSize);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }


    [Fact]
    public async Task List_RejectsSearchLongerThan120Characters()
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, new string('x', 121), "all", 1, 10);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }

    [Fact]
    public async Task List_ForwardsValidatedFiltersAndPaginationToService()
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, "Acme", "active", 2, 25);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(1, service.ListCalls);
        Assert.Equal(workspaceId, service.WorkspaceId);
        Assert.Equal("Acme", service.Search);
        Assert.Equal("active", service.Status);
        Assert.Equal(2, service.Page);
        Assert.Equal(25, service.PageSize);
    }

    [Fact]
    public async Task List_AcceptsMaximumSearchLengthAndPageSize()
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = CreateController(service, new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, new string('a', 120), "all", 1, 100);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(1, service.ListCalls);
        Assert.Equal(120, service.Search!.Length);
        Assert.Equal(100, service.PageSize);
    }
}
