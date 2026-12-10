using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Modules.Clients.Services;

public sealed class ClientService(TaskFlowDbContext db) : IClientService
{
    public async Task<ClientListResponse> ListAsync(Guid workspaceId, string? search, string? status, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Clients.AsNoTracking().Where(x => x.WorkspaceId == workspaceId);
        if (!string.IsNullOrWhiteSpace(status) && status != "all")
            query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Company.Contains(term) || x.NormalizedEmail.Contains(term.ToUpper()));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).Select(x => ToResponse(x)).ToListAsync(ct);
        return new ClientListResponse(items, page, pageSize, total);
    }

    public async Task<ClientResponse?> GetAsync(Guid workspaceId, Guid clientId, CancellationToken ct)
    {
        var client = await db.Clients.AsNoTracking()
            .FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.Id == clientId, ct);
        return client is null ? null : ToResponse(client);
    }

    public async Task<ClientResponse> CreateAsync(Guid workspaceId, Guid userId, CreateClientRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();
        var duplicate = await db.Clients.AnyAsync(x => x.WorkspaceId == workspaceId && x.NormalizedEmail == normalizedEmail, ct);
        if (duplicate) throw new InvalidOperationException("A client with this email already exists in the workspace.");

        var now = DateTime.UtcNow;
        var client = new Client
        {
            WorkspaceId = workspaceId, CreatedByUserId = userId,
            Name = request.Name.Trim(), Company = request.Company.Trim(),
            Email = email, NormalizedEmail = normalizedEmail,
            Phone = Clean(request.Phone), JobTitle = Clean(request.JobTitle), Notes = Clean(request.Notes),
            Relationship = request.Relationship, Status = "active",
            CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);
        return ToResponse(client);
    }

    public async Task<ClientResponse?> UpdateAsync(Guid workspaceId, Guid clientId, UpdateClientRequest request, CancellationToken ct)
    {
        var client = await db.Clients.FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.Id == clientId, ct);
        if (client is null) return null;
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await db.Clients.AnyAsync(x => x.WorkspaceId == workspaceId && x.Id != clientId && x.NormalizedEmail == normalizedEmail, ct))
            throw new InvalidOperationException("A client with this email already exists in the workspace.");
        client.Name = request.Name.Trim(); client.Company = request.Company.Trim();
        client.Email = request.Email.Trim(); client.NormalizedEmail = normalizedEmail;
        client.Phone = Clean(request.Phone); client.JobTitle = Clean(request.JobTitle);
        client.Notes = Clean(request.Notes); client.Relationship = request.Relationship;
        client.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return ToResponse(client);
    }

    public async Task<bool> SetArchivedAsync(Guid workspaceId, Guid clientId, bool archived, CancellationToken ct)
    {
        var client = await db.Clients.FirstOrDefaultAsync(x => x.WorkspaceId == workspaceId && x.Id == clientId, ct);
        if (client is null) return false;
        client.Status = archived ? "archived" : "active";
        client.ArchivedAtUtc = archived ? DateTime.UtcNow : null;
        client.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static ClientResponse ToResponse(Client x) => new(
        x.Id, x.Name, x.Company, x.Email, x.Phone, x.JobTitle, x.Notes,
        x.Relationship, x.Status, x.CreatedAtUtc, x.UpdatedAtUtc, x.ArchivedAtUtc);
}
