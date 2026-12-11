namespace TaskFlow.Api.Modules.Workspaces.Entities;

public sealed class WorkspaceMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member";
    public DateTime JoinedAtUtc { get; set; }
}
