using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients", table =>
        {
            table.HasCheckConstraint("CK_Clients_Status", "[Status] IN ('active', 'invited', 'archived')");
            table.HasCheckConstraint("CK_Clients_Relationship", "[Relationship] IN ('corporate', 'individual')");
            table.HasCheckConstraint("CK_Clients_NormalizedEmail_NotEmpty", "LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Company).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.JobTitle).HasMaxLength(120);
        builder.Property(x => x.Notes).HasMaxLength(4000);
        builder.Property(x => x.Relationship).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.WorkspaceId, x.NormalizedEmail }).IsUnique();
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.CreatedAtUtc });
        builder.HasIndex(x => x.CreatedByUserId);
    }
}
