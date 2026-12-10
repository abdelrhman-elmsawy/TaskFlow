using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Modules.Clients.DTOs;

public sealed record CreateClientRequest(
    [property: Required, StringLength(160, MinimumLength = 2), RegularExpression(@".*\S.*")] string Name,
    [property: Required, StringLength(180, MinimumLength = 2), RegularExpression(@".*\S.*")] string Company,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: StringLength(40)] string? Phone,
    [property: StringLength(120)] string? JobTitle,
    [property: StringLength(4000)] string? Notes,
    [property: Required, RegularExpression("^(corporate|individual)$")] string Relationship = "corporate");

public sealed record UpdateClientRequest(
    [property: Required, StringLength(160, MinimumLength = 2), RegularExpression(@".*\S.*")] string Name,
    [property: Required, StringLength(180, MinimumLength = 2), RegularExpression(@".*\S.*")] string Company,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: StringLength(40)] string? Phone,
    [property: StringLength(120)] string? JobTitle,
    [property: StringLength(4000)] string? Notes,
    [property: Required, RegularExpression("^(corporate|individual)$")] string Relationship = "corporate");

public sealed record ClientResponse(
    Guid Id, string Name, string Company, string Email, string? Phone,
    string? JobTitle, string? Notes, string Relationship, string Status,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc, DateTime? ArchivedAtUtc);

public sealed record ClientListResponse(
    IReadOnlyList<ClientResponse> Items, int Page, int PageSize, int TotalCount);
