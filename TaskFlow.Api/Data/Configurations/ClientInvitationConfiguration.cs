using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ClientInvitationConfiguration : IEntityTypeConfiguration<ClientInvitation>
{
    public void Configure(EntityTypeBuilder<ClientInvitation> builder)
    {
        builder.ToTable("ClientInvitations", table =>
        {
            table.HasCheckConstraint("CK_ClientInvitations_Email_NotEmpty",
                "LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0");
            table.HasCheckConstraint("CK_ClientInvitations_TokenHash_Length", "LEN([TokenHash]) = 64");
            table.HasCheckConstraint("CK_ClientInvitations_Expiry", "[ExpiresAtUtc] > [CreatedAtUtc]");
            table.HasCheckConstraint("CK_ClientInvitations_CompletionState",
                "NOT ([AcceptedAtUtc] IS NOT NULL AND [RevokedAtUtc] IS NOT NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ClientId, x.NormalizedEmail }).IsUnique();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.ClientId, x.ExpiresAtUtc, x.AcceptedAtUtc, x.RevokedAtUtc });
    }
}
