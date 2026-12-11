using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Deliverables.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ChangeRequestConfiguration : IEntityTypeConfiguration<ChangeRequest>
{
    public void Configure(EntityTypeBuilder<ChangeRequest> builder)
    {
        builder.ToTable("ChangeRequests", table =>
        {
            table.HasCheckConstraint("CK_ChangeRequests_Status", "[Status] IN ('open', 'resolved', 'rejected')");
            table.HasCheckConstraint("CK_ChangeRequests_Description_NotEmpty",
                "LEN(LTRIM(RTRIM([Description]))) > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasOne<DeliverableVersion>().WithMany().HasForeignKey(x => x.DeliverableVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DeliverableVersionId, x.Status, x.CreatedAtUtc });
    }
}
