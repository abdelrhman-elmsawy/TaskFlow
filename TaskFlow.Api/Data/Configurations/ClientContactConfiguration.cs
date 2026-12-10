using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ClientContactConfiguration : IEntityTypeConfiguration<ClientContact>
{
    public void Configure(EntityTypeBuilder<ClientContact> builder)
    {
        builder.ToTable("ClientContacts", table =>
            table.HasCheckConstraint("CK_ClientContacts_NormalizedEmail_NotEmpty",
                "LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.JobTitle).HasMaxLength(120);
        builder.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.ClientId, x.NormalizedEmail }).IsUnique();
        builder.HasIndex(x => new { x.ClientId, x.IsPrimary });
        // SQL Server enforces at most one primary contact per client, including concurrent writes.
        builder.HasIndex(x => x.ClientId).IsUnique().HasFilter("[IsPrimary] = 1");
    }
}
