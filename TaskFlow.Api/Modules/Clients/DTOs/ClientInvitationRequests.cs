using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Clients.DTOs;

public sealed record CreateClientInvitationRequest(
    [property: Required, EmailAddress, StringLength(254)] string Email);

public sealed record AcceptClientInvitationRequest(
    [property: Required, StringLength(256, MinimumLength = 32)] string Token);

public sealed record ClientInvitationDetailsResponse(string ClientName, string Email, DateTime ExpiresAtUtc);

public sealed record ClientInvitationResponse(
    Guid Id, Guid ClientId, string Email, DateTime CreatedAtUtc, DateTime ExpiresAtUtc,
    DateTime? AcceptedAtUtc, DateTime? RevokedAtUtc);
