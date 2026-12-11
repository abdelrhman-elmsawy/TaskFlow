namespace TaskFlow.Api.Modules.Deliverables.Entities;

public sealed class DeliverableReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeliverableVersionId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
