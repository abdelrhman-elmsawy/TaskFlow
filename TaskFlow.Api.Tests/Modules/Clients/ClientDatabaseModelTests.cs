using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.Entities;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Clients;

public sealed class ClientDatabaseModelTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlServer("Server=localhost;Database=TaskFlowModelTests;User Id=model_test;Password=not-a-real-password;TrustServerCertificate=True").Options);

    private static IEntityType Entity<T>(TaskFlowDbContext db) =>
        db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(T))!;

    [Fact]
    public void ClientModel_DeclaresWorkspaceScopedEmailUniquenessAndCheckConstraints()
    {
        using var db = CreateDb();
        var entity = Entity<Client>(db);
        var uniqueEmail = entity.GetIndexes().Single(x =>
            x.IsUnique && x.Properties.Select(p => p.Name).SequenceEqual(new[] { "WorkspaceId", "NormalizedEmail" }));

        Assert.True(uniqueEmail.IsUnique);
        var checks = entity.GetCheckConstraints().Select(x => x.Name).ToHashSet();
        Assert.Contains("CK_Clients_Status", checks);
        Assert.Contains("CK_Clients_Relationship", checks);
        Assert.Contains("CK_Clients_NormalizedEmail_NotEmpty", checks);
    }

    [Fact]
    public void ContactModel_DeclaresUniqueNormalizedEmailAndFilteredPrimaryConstraint()
    {
        using var db = CreateDb();
        var entity = Entity<ClientContact>(db);
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ClientId", "NormalizedEmail" }));
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ClientId" }) &&
            x.GetFilter() == "[IsPrimary] = 1");
        Assert.Contains(entity.GetCheckConstraints(), x =>
            x.Name == "CK_ClientContacts_NormalizedEmail_NotEmpty");
    }

    [Fact]
    public void ActivityModel_RestrictsActionsAtDatabaseLevel()
    {
        using var db = CreateDb();
        var entity = Entity<ClientActivityEvent>(db);
        var actionConstraint = Assert.Single(entity.GetCheckConstraints(), x =>
            x.Name == "CK_ClientActivityEvents_Action");
        Assert.NotNull(actionConstraint.Sql);
        foreach (var action in new[]
        {
            "ClientCreated", "ClientUpdated", "ClientArchived", "ClientRestored",
            "ContactCreated", "ContactUpdated", "ContactDeleted"
        })
            Assert.Contains($"'{action}'", actionConstraint.Sql, StringComparison.Ordinal);
    }

    [Fact]
    public void ActivityModel_RestrictsClientDeletionAndIndexesWorkspaceClientTimeline()
    {
        using var db = CreateDb();
        var entity = Entity<ClientActivityEvent>(db);
        var clientForeignKey = entity.GetForeignKeys().Single(x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ClientId" }));

        Assert.Equal(DeleteBehavior.Restrict, clientForeignKey.DeleteBehavior);
        Assert.Contains(entity.GetIndexes(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "WorkspaceId", "ClientId", "OccurredAtUtc" }));
        Assert.Contains(entity.GetIndexes(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "WorkspaceId", "OccurredAtUtc" }));
        Assert.Contains(entity.GetIndexes(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ActorUserId" }));
        Assert.Equal(1000, entity.FindProperty(nameof(ClientActivityEvent.MetadataJson))!.GetMaxLength());
    }
}
