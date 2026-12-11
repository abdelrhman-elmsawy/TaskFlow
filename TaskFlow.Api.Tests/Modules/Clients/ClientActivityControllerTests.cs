using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.Controllers;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Workspaces.Entities;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientActivityControllerTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void AddWorkspaceMember(TaskFlowDbContext db, Guid workspaceId, Guid userId)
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
    public async Task List_ReturnsForbidWhenCallerHasWorkspaceClaimButIsNotAMember()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientActivityController(db,
            new TestCurrentUser(Guid.NewGuid(), workspaceId));

        var result = await controller.List(workspaceId, Guid.NewGuid(), 1, 20, CancellationToken.None);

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
        var authorizedUserId = Guid.NewGuid();
        AddWorkspaceMember(db, authorizedWorkspaceId, authorizedUserId);
        var controller = new ClientActivityController(db,
            new TestCurrentUser(authorizedUserId, authorizedWorkspaceId));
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

        var userId = Guid.NewGuid();
        AddWorkspaceMember(db, workspaceId, userId);
        var controller = new ClientActivityController(db,
            new TestCurrentUser(userId, workspaceId));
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
        var userId = Guid.NewGuid();
        AddWorkspaceMember(db, workspaceId, userId);
        var controller = new ClientActivityController(db,
            new TestCurrentUser(userId, workspaceId));

        var result = await controller.List(workspaceId, Guid.NewGuid(), page, pageSize, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task List_ReturnsDeterministicPageAndTotalCount()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var client = NewClient(workspaceId);
        db.Clients.Add(client);
        var older = Event(workspaceId, client.Id, "ClientCreated");
        older.Id = Guid.Parse("00000000-0000-0000-0000-000000000003");
        older.OccurredAtUtc = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var newerFirst = Event(workspaceId, client.Id, "ClientUpdated");
        newerFirst.Id = Guid.Parse("00000000-0000-0000-0000-000000000001");
        newerFirst.OccurredAtUtc = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc);
        var newerSecond = Event(workspaceId, client.Id, "ClientArchived");
        newerSecond.Id = Guid.Parse("00000000-0000-0000-0000-000000000002");
        newerSecond.OccurredAtUtc = newerFirst.OccurredAtUtc;
        db.ClientActivityEvents.AddRange(older, newerFirst, newerSecond);
        await db.SaveChangesAsync();

        var userId = Guid.NewGuid();
        AddWorkspaceMember(db, workspaceId, userId);
        var controller = new ClientActivityController(db,
            new TestCurrentUser(userId, workspaceId));

        var firstPageResult = Assert.IsType<OkObjectResult>(await controller.List(
            workspaceId, client.Id, 1, 2, CancellationToken.None));
        var firstPage = firstPageResult.Value!;
        var firstItems = (System.Collections.IEnumerable)firstPage.GetType().GetProperty("items")!.GetValue(firstPage)!;
        var firstIds = firstItems.Cast<object>()
            .Select(x => (Guid)x.GetType().GetProperty("Id")!.GetValue(x)!).ToArray();
        Assert.Equal(new[] { newerFirst.Id, newerSecond.Id }, firstIds);
        Assert.Equal(3, (int)firstPage.GetType().GetProperty("totalCount")!.GetValue(firstPage)!);

        var secondPageResult = Assert.IsType<OkObjectResult>(await controller.List(
            workspaceId, client.Id, 2, 2, CancellationToken.None));
        var secondPage = secondPageResult.Value!;
        var secondItems = (System.Collections.IEnumerable)secondPage.GetType().GetProperty("items")!.GetValue(secondPage)!;
        var secondIds = secondItems.Cast<object>()
            .Select(x => (Guid)x.GetType().GetProperty("Id")!.GetValue(x)!).ToArray();
        Assert.Equal(new[] { older.Id }, secondIds);
        Assert.Equal(3, (int)secondPage.GetType().GetProperty("totalCount")!.GetValue(secondPage)!);
    }

    [Fact]
    public async Task List_ReturnsUnauthorizedForUnauthenticatedActor()
    {
        await using var db = CreateDb();
        var workspaceId = Guid.NewGuid();
        var controller = new ClientActivityController(db,
            new TestCurrentUser(null, workspaceId, authenticated: false));

        var result = await controller.List(workspaceId, Guid.NewGuid(), 1, 20, CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result);
    }
}
