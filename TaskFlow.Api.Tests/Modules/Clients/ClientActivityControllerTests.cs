using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.Controllers;
using TaskFlow.Api.Modules.Clients.Entities;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientActivityControllerTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static Client NewClient(Guid workspaceId) => new()
    {
        WorkspaceId = workspaceId, CreatedByUserId = Guid.NewGuid(), Name = "Client",
        Company = "Example", Email = Guid.NewGuid() + "@example.com",
        NormalizedEmail = Guid.NewGuid().ToString("N").ToUpperInvariant() + "@EXAMPLE.COM",
        CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
    };

    private static ClientActivityEvent Event(Guid workspaceId, Guid clientId, string action) => new()
    {
        WorkspaceId = workspaceId, ClientId = clientId, ActorUserId = Guid.NewGuid(),
        Action = action, MetadataJson = "{\"source\":\"client-module\"}", OccurredAtUtc = DateTime.UtcNow
    };

    [Fact]
    public async Task List_ReturnsForbidWhenWorkspaceClaimDoesNotMatchRoute()
    {
        await using var db = CreateDb();
        var controller = new ClientActivityController(db,
            new TestCurrentUser(Guid.NewGuid(), Guid.NewGuid()));

        var result = await controller.List(Guid.NewGuid(), Guid.NewGuid(), 1, 20, CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task List_ReturnsNotFoundForClientOutsideAuthorizedWorkspace()
    {
        await using var db = CreateDb();
        var client = NewClient(Guid.NewGuid());
        db.Clients.Add(client);
        db.ClientActivityEvents.Add(Event(client.WorkspaceId, client.Id, "ClientCreated"));
        await db.SaveChangesAsync();

        var authorizedWorkspaceId = Guid.NewGuid();
        var controller = new ClientActivityController(db,
            new TestCurrentUser(Guid.NewGuid(), authorizedWorkspaceId));
        var result = await controller.List(authorizedWorkspaceId, client.Id, 1, 20, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task List_ReturnsOnlyEventsForTheAuthorizedClientAndWorkspace()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var otherWorkspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        var otherClient = NewClient(otherWorkspaceId);
        db.Clients.AddRange(client, otherClient);
        db.ClientActivityEvents.AddRange(
            Event(workspaceId, client.Id, "ClientCreated"),
            Event(workspaceId, client.Id, "ClientUpdated"),
            Event(otherWorkspaceId, otherClient.Id, "ClientCreated"));
        await db.SaveChangesAsync();

        var controller = new ClientActivityController(db,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));
        var result = await controller.List(workspaceId, client.Id, 1, 20, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var totalCount = (int)ok.Value!.GetType().GetProperty("totalCount")!.GetValue(ok.Value)!;
        Assert.Equal(2, totalCount);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task List_RejectsInvalidPagination(int page, int pageSize)
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientActivityController(db,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, Guid.NewGuid(), page, pageSize, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }
}
