namespace TaskFlow.Api.Modules.Clients.Entities;

public sealed class ClientUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Guid UserId { get; set; }
    public DateTime LinkedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
}
