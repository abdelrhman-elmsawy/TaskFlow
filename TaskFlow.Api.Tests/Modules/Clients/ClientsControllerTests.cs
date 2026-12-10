using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Clients.Controllers;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientsControllerTests
{
    private sealed class RecordingClientService : IClientService
    {
        public int ListCalls { get; private set; }
        public Guid WorkspaceId { get; private set; }
        public string? Search { get; private set; }
        public string? Status { get; private set; }
        public int Page { get; private set; }
        public int PageSize { get; private set; }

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

        public Task<ClientResponse?> GetAsync(Guid workspaceId, Guid clientId, CancellationToken cancellationToken) =>
            Task.FromResult<ClientResponse?>(null);
        public Task<ClientResponse> CreateAsync(Guid workspaceId, CreateClientRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<ClientResponse?> UpdateAsync(Guid workspaceId, Guid clientId, UpdateClientRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<bool> SetArchivedAsync(Guid workspaceId, Guid clientId, bool archived, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    [Fact]
    public async Task List_ReturnsForbidWhenWorkspaceClaimDoesNotMatchRoute()
    {
        var service = new RecordingClientService();
        var controller = new ClientsController(service,
            new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));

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
        var controller = new ClientsController(service,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, search, status, page, pageSize);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }


    [Fact]
    public async Task List_RejectsSearchLongerThan120Characters()
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientsController(service,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, new string('x', 121), "all", 1, 10);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, service.ListCalls);
    }

    [Fact]
    public async Task List_ForwardsValidatedFiltersAndPaginationToService()
    {
        var service = new RecordingClientService();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientsController(service,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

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
        var controller = new ClientsController(service,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, new string('a', 120), "all", 1, 100);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(1, service.ListCalls);
        Assert.Equal(120, service.Search!.Length);
        Assert.Equal(100, service.PageSize);
    }
}
