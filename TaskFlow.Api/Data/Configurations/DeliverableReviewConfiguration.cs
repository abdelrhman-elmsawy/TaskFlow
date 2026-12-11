using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Deliverables.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class DeliverableReviewConfiguration : IEntityTypeConfiguration<DeliverableReview>
{
    public void Configure(EntityTypeBuilder<DeliverableReview> builder)
    {
        builder.ToTable("DeliverableReviews", table =>
            table.HasCheckConstraint("CK_DeliverableReviews_Decision",
                "[Decision] IN ('approved', 'changes-requested', 'rejected')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Decision).HasMaxLength(24).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(2000);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.HasOne<DeliverableVersion>().WithMany().HasForeignKey(x => x.DeliverableVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DeliverableVersionId, x.ReviewerUserId, x.IdempotencyKey }).IsUnique();
    }
}
