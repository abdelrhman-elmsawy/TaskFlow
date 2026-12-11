namespace TaskFlow.Api.Modules.Clients.DTOs;

public sealed record ClientProjectAccessResponse(
    Guid Id, Guid ClientId, Guid ProjectId, Guid GrantedByUserId,
    DateTime GrantedAtUtc, DateTime? RevokedAtUtc, bool IsActive);
