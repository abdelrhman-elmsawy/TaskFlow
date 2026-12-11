using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Projects.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ClientProjectAccessConfiguration : IEntityTypeConfiguration<ClientProjectAccess>
{
    public void Configure(EntityTypeBuilder<ClientProjectAccess> builder)
    {
        builder.ToTable("ClientProjectAccess", table =>
            table.HasCheckConstraint("CK_ClientProjectAccess_RevocationState",
                "(([IsActive] = 1 AND [RevokedAtUtc] IS NULL) OR ([IsActive] = 0 AND [RevokedAtUtc] IS NOT NULL))"));
        builder.HasKey(x => x.Id);
        builder.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.GrantedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClientId, x.ProjectId }).IsUnique();
        builder.HasIndex(x => new { x.ProjectId, x.IsActive });
    }
}
