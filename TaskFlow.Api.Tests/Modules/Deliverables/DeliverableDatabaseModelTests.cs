using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Deliverables.Entities;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Deliverables;

public sealed class DeliverableDatabaseModelTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlServer("Server=localhost;Database=TaskFlowModelTests;User Id=model_test;Password=not-a-real-password;TrustServerCertificate=True").Options);

    private static IEntityType Entity<T>(TaskFlowDbContext db) =>
        db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(T))!;

    [Fact]
    public void DeliverableModel_RestrictsLifecycleAndIndexesClientProjectScope()
    {
        using var db = CreateDb();
        var entity = Entity<Deliverable>(db);
        var status = Assert.Single(entity.GetCheckConstraints(), x => x.Name == "CK_Deliverables_Status");
        Assert.True(entity.FindProperty(nameof(Deliverable.RowVersion))!.IsConcurrencyToken);
        Assert.Contains("'draft'", status.Sql, StringComparison.Ordinal);
        Assert.Contains("'changes-requested'", status.Sql, StringComparison.Ordinal);
        Assert.Contains(entity.GetIndexes(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ClientId", "ProjectId" }));
        Assert.Contains(entity.GetForeignKeys(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ProjectId" }) &&
            x.DeleteBehavior == DeleteBehavior.Restrict);
    }

    [Fact]
    public void DeliverableVersionModel_EnforcesImmutableSequenceAndUniqueStorageKey()
    {
        using var db = CreateDb();
        var entity = Entity<DeliverableVersion>(db);
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "DeliverableId", "VersionNumber" }));
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "StorageKey" }));
        Assert.Contains(entity.GetCheckConstraints(), x => x.Name == "CK_DeliverableVersions_VersionNumber");
        Assert.Contains(entity.GetCheckConstraints(), x => x.Name == "CK_DeliverableVersions_SizeBytes");
        Assert.Contains(entity.GetCheckConstraints(), x => x.Name == "CK_DeliverableVersions_Sha256");
    }

    [Fact]
    public void ReviewAndChangeRequestModels_EnforceDecisionsAndIdempotency()
    {
        using var db = CreateDb();
        var review = Entity<DeliverableReview>(db);
        Assert.Contains(review.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "DeliverableVersionId", "ReviewerUserId", "IdempotencyKey" }));
        Assert.Contains(review.GetCheckConstraints(), x => x.Name == "CK_DeliverableReviews_Decision");
        var change = Entity<ChangeRequest>(db);
        Assert.Contains(change.GetCheckConstraints(), x => x.Name == "CK_ChangeRequests_Status");
        Assert.Contains(change.GetCheckConstraints(), x => x.Name == "CK_ChangeRequests_Description_NotEmpty");
    }
}
