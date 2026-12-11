namespace TaskFlow.Api.Modules.Clients.DTOs;

public sealed record ClientUserResponse(
    Guid UserId, string? DisplayName, string? Email, bool IsActive, DateTime LinkedAtUtc, DateTime? RevokedAtUtc);
