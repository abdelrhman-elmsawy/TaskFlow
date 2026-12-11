using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Workspaces.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class WorkspaceMemberConfiguration : IEntityTypeConfiguration<WorkspaceMember>
{
    public void Configure(EntityTypeBuilder<WorkspaceMember> builder)
    {
        builder.ToTable("WorkspaceMembers", table =>
            table.HasCheckConstraint("CK_WorkspaceMembers_Role",
                "[Role] IN ('Owner', 'Admin', 'Member', 'Viewer')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Role).HasMaxLength(20).IsRequired();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId }).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.WorkspaceId });
    }
}
