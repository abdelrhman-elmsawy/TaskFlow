using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Modules.Clients.Services;

public sealed class ClientContactService(TaskFlowDbContext db, IClientActivityService activity, ICurrentUserService currentUser) : IClientContactService
{
    public async Task<IReadOnlyList<ClientContactResponse>?> ListAsync(Guid workspaceId, Guid clientId, CancellationToken ct)
    {
        EnsureWorkspaceActor(workspaceId);
        if (!await db.Clients.AnyAsync(x => x.Id == clientId && x.WorkspaceId == workspaceId, ct)) return null;
        return await db.Set<ClientContact>().AsNoTracking()
            .Where(x => x.ClientId == clientId)
            .OrderByDescending(x => x.IsPrimary).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => ToResponse(x)).ToListAsync(ct);
    }

    public async Task<ClientContactResponse?> CreateAsync(Guid workspaceId, Guid clientId, CreateClientContactRequest request, CancellationToken ct)
    {
        EnsureWorkspaceActor(workspaceId);
        var client = await db.Clients.FirstOrDefaultAsync(x => x.Id == clientId && x.WorkspaceId == workspaceId, ct);
        if (client is null) return null;
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await db.Set<ClientContact>().AnyAsync(x => x.ClientId == clientId && x.NormalizedEmail == normalizedEmail, ct))
            throw new InvalidOperationException("A contact with this email already exists for the client.");

        var now = DateTime.UtcNow;
        var contact = new ClientContact
        {
            ClientId = clientId, Name = request.Name.Trim(), Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail, Phone = Clean(request.Phone), JobTitle = Clean(request.JobTitle),
            IsPrimary = request.IsPrimary, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        if (contact.IsPrimary)
            await ClearPrimaryAsync(clientId, ct);
        db.Add(contact);
        await activity.AddAsync(workspaceId, clientId, "ContactCreated", ct);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (SqlServerConstraintErrors.IsUniqueConstraintViolation(ex))
        {
            throw new InvalidOperationException("The contact email or primary-contact state conflicts with another update. Refresh and retry.", ex);
        }
        return ToResponse(contact);
    }

    public async Task<ClientContactResponse?> UpdateAsync(Guid workspaceId, Guid clientId, Guid contactId, UpdateClientContactRequest request, CancellationToken ct)
    {
        EnsureWorkspaceActor(workspaceId);
        var contact = await db.Set<ClientContact>().FirstOrDefaultAsync(x =>
            x.Id == contactId && x.ClientId == clientId &&
            db.Clients.Any(c => c.Id == clientId && c.WorkspaceId == workspaceId), ct);
        if (contact is null) return null;
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await db.Set<ClientContact>().AnyAsync(x => x.ClientId == clientId && x.Id != contactId && x.NormalizedEmail == normalizedEmail, ct))
            throw new InvalidOperationException("A contact with this email already exists for the client.");

        contact.Name = request.Name.Trim(); contact.Email = request.Email.Trim();
        contact.NormalizedEmail = normalizedEmail; contact.Phone = Clean(request.Phone);
        contact.JobTitle = Clean(request.JobTitle); contact.IsPrimary = request.IsPrimary;
        contact.UpdatedAtUtc = DateTime.UtcNow;
        if (contact.IsPrimary) await ClearPrimaryAsync(clientId, ct, contactId);
        await activity.AddAsync(workspaceId, clientId, "ContactUpdated", ct);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (SqlServerConstraintErrors.IsUniqueConstraintViolation(ex))
        {
            throw new InvalidOperationException("The contact email or primary-contact state conflicts with another update. Refresh and retry.", ex);
        }
        return ToResponse(contact);
    }

    public async Task<bool> DeleteAsync(Guid workspaceId, Guid clientId, Guid contactId, CancellationToken ct)
    {
        EnsureWorkspaceActor(workspaceId);
        var contact = await db.Set<ClientContact>().FirstOrDefaultAsync(x =>
            x.Id == contactId && x.ClientId == clientId &&
            db.Clients.Any(c => c.Id == clientId && c.WorkspaceId == workspaceId), ct);
        if (contact is null) return false;
        db.Remove(contact);
        await activity.AddAsync(workspaceId, clientId, "ContactDeleted", ct);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private void EnsureWorkspaceActor(Guid workspaceId)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid || currentUser.WorkspaceId != workspaceId)
            throw new UnauthorizedAccessException("An authenticated workspace actor is required.");
    }

    private async Task ClearPrimaryAsync(Guid clientId, CancellationToken ct, Guid? exceptId = null)
    {
        var current = await db.Set<ClientContact>().Where(x => x.ClientId == clientId && x.IsPrimary &&
            (exceptId == null || x.Id != exceptId)).ToListAsync(ct);
        foreach (var item in current) { item.IsPrimary = false; item.UpdatedAtUtc = DateTime.UtcNow; }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static ClientContactResponse ToResponse(ClientContact x) => new(
        x.Id, x.ClientId, x.Name, x.Email, x.Phone, x.JobTitle, x.IsPrimary, x.CreatedAtUtc, x.UpdatedAtUtc);
}
