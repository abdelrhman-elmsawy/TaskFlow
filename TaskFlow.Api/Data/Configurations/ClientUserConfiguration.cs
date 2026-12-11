using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ClientUserConfiguration : IEntityTypeConfiguration<ClientUser>
{
    public void Configure(EntityTypeBuilder<ClientUser> builder)
    {
        builder.ToTable("ClientUsers", table =>
            table.HasCheckConstraint("CK_ClientUsers_RevocationState",
                "(([IsActive] = 1 AND [RevokedAtUtc] IS NULL) OR ([IsActive] = 0 AND [RevokedAtUtc] IS NOT NULL))"));
        builder.HasKey(x => x.Id);
        builder.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClientId, x.UserId }).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.IsActive });
    }
}
