namespace TaskFlow.Api.Modules.Projects.Entities;

public sealed class ProjectMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member";
    public DateTime AddedAtUtc { get; set; }
}
