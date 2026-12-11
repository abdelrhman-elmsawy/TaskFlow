using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Projects.Entities;
using TaskFlow.Api.Modules.Workspaces.Entities;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Workspaces;

public sealed class WorkspaceProjectDatabaseModelTests
{
    private static TaskFlowDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlServer("Server=localhost;Database=TaskFlowModelTests;User Id=model_test;Password=not-a-real-password;TrustServerCertificate=True").Options);

    private static IEntityType Entity<T>(TaskFlowDbContext db) =>
        db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(T))!;

    [Fact]
    public void WorkspaceModel_EnforcesUniqueSlugAndOwnerRelationship()
    {
        using var db = CreateDb();
        var entity = Entity<Workspace>(db);
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "Slug" }));
        Assert.Contains(entity.GetForeignKeys(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "OwnerUserId" }) &&
            x.DeleteBehavior == DeleteBehavior.Restrict);
        Assert.Contains(entity.GetCheckConstraints(), x => x.Name == "CK_Workspaces_Name_NotEmpty");
        Assert.Contains(entity.GetCheckConstraints(), x => x.Name == "CK_Workspaces_Slug_NotEmpty");
    }

    [Fact]
    public void WorkspaceMemberModel_EnforcesOneMembershipPerUserAndValidRoles()
    {
        using var db = CreateDb();
        var entity = Entity<WorkspaceMember>(db);
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "WorkspaceId", "UserId" }));
        var role = Assert.Single(entity.GetCheckConstraints(), x => x.Name == "CK_WorkspaceMembers_Role");
        Assert.Contains("'Owner'", role.Sql, StringComparison.Ordinal);
        Assert.Contains("'Viewer'", role.Sql, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectModel_IsWorkspaceScopedAndHasSafeDeleteBehavior()
    {
        using var db = CreateDb();
        var entity = Entity<Project>(db);
        Assert.Contains(entity.GetForeignKeys(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "WorkspaceId" }) &&
            x.DeleteBehavior == DeleteBehavior.Restrict);
        Assert.Contains(entity.GetIndexes(), x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "WorkspaceId", "Status", "UpdatedAtUtc" }));
        Assert.Contains(entity.GetCheckConstraints(), x => x.Name == "CK_Projects_Status");
    }

    [Fact]
    public void ProjectMemberModel_EnforcesUniqueMembershipAndLimitedRoles()
    {
        using var db = CreateDb();
        var entity = Entity<ProjectMember>(db);
        Assert.Contains(entity.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { "ProjectId", "UserId" }));
        var role = Assert.Single(entity.GetCheckConstraints(), x => x.Name == "CK_ProjectMembers_Role");
        Assert.Contains("'Member'", role.Sql, StringComparison.Ordinal);
        Assert.Contains("'Viewer'", role.Sql, StringComparison.Ordinal);
    }
}
