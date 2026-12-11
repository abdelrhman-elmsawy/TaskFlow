namespace TaskFlow.Api.Modules.Clients.Entities;

public sealed class ClientProjectAccess
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid GrantedByUserId { get; set; }
    public DateTime GrantedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}
