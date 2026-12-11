namespace TaskFlow.Api.Modules.Deliverables.Entities;

public sealed class ChangeRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeliverableVersionId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "open";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
}
