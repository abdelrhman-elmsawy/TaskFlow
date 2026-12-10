using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Clients.DTOs;

public sealed record CreateClientContactRequest(
    [property: Required, StringLength(160, MinimumLength = 2), RegularExpression(@".*\S.*")] string Name,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: StringLength(40)] string? Phone,
    [property: StringLength(120)] string? JobTitle,
    bool IsPrimary = false);

public sealed record UpdateClientContactRequest(
    [property: Required, StringLength(160, MinimumLength = 2), RegularExpression(@".*\S.*")] string Name,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: StringLength(40)] string? Phone,
    [property: StringLength(120)] string? JobTitle,
    bool IsPrimary = false);

public sealed record ClientContactResponse(
    Guid Id, Guid ClientId, string Name, string Email, string? Phone,
    string? JobTitle, bool IsPrimary, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
