using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Deliverables.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class DeliverableVersionConfiguration : IEntityTypeConfiguration<DeliverableVersion>
{
    public void Configure(EntityTypeBuilder<DeliverableVersion> builder)
    {
        builder.ToTable("DeliverableVersions", table =>
        {
            table.HasCheckConstraint("CK_DeliverableVersions_VersionNumber", "[VersionNumber] > 0");
            table.HasCheckConstraint("CK_DeliverableVersions_SizeBytes", "[SizeBytes] > 0");
            table.HasCheckConstraint("CK_DeliverableVersions_Sha256", "LEN([Sha256]) = 64 AND [Sha256] NOT LIKE '%[^0-9A-Fa-f]%'");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StorageKey).HasMaxLength(300).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        builder.HasOne<Deliverable>().WithMany().HasForeignKey(x => x.DeliverableId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DeliverableId, x.VersionNumber }).IsUnique();
        builder.HasIndex(x => x.StorageKey).IsUnique();
    }
}
