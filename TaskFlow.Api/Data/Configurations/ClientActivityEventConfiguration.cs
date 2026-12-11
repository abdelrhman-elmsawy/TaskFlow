using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Data.Configurations;

public sealed class ClientActivityEventConfiguration : IEntityTypeConfiguration<ClientActivityEvent>
{
    public void Configure(EntityTypeBuilder<ClientActivityEvent> builder)
    {
        builder.ToTable("ClientActivityEvents", table =>
            table.HasCheckConstraint("CK_ClientActivityEvents_Action",
                "[Action] IN ('ClientCreated', 'ClientUpdated', 'ClientArchived', 'ClientRestored', 'ContactCreated', 'ContactUpdated', 'ContactDeleted', 'DeliverableApproved', 'DeliverableChangesRequested', 'DeliverableRejected', 'DeliverablePublished')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(80).IsRequired();
        builder.Property(x => x.MetadataJson).HasMaxLength(1000);
        builder.HasOne<Client>().WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaskFlow.Api.Modules.Projects.Entities.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.WorkspaceId, x.ClientId, x.ProjectId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.WorkspaceId, x.ClientId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.WorkspaceId, x.OccurredAtUtc });
        builder.HasIndex(x => x.ActorUserId);
    }
}
