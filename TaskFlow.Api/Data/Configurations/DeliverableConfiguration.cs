using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Deliverables.Entities;
using TaskFlow.Api.Modules.Projects.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class DeliverableConfiguration : IEntityTypeConfiguration<Deliverable>
{
    public void Configure(EntityTypeBuilder<Deliverable> builder)
    {
        builder.ToTable("Deliverables", table =>
        {
            table.HasCheckConstraint("CK_Deliverables_Title_NotEmpty", "LEN(LTRIM(RTRIM([Title]))) > 0");
            table.HasCheckConstraint("CK_Deliverables_Status",
                "[Status] IN ('draft', 'submitted', 'published', 'approved', 'changes-requested', 'rejected')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.InternalNotes).HasMaxLength(4000);
        builder.Property(x => x.Status).HasMaxLength(24).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ProjectId, x.Status, x.UpdatedAtUtc });
        builder.HasIndex(x => new { x.ClientId, x.ProjectId });
    }
}
