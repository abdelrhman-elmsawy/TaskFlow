namespace TaskFlow.Api.Modules.Clients.Entities;

public sealed class ClientActivityEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public Guid ClientId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    // Deliberately limited to non-sensitive field names; never persist submitted values.
    public string? MetadataJson { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
