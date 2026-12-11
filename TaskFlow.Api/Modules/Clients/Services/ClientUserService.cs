using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;

namespace TaskFlow.Api.Modules.Clients.Services;

public sealed class ClientUserService(TaskFlowDbContext db, ICurrentUserService currentUser) : IClientUserService
{
    public async Task<IReadOnlyList<ClientUserResponse>?> ListAsync(
        Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        await EnsureWorkspaceAdminAsync(workspaceId, actorId, cancellationToken);
        var clientExists = await db.Clients.AnyAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId, cancellationToken);
        if (!clientExists) return null;
        return await (
            from mapping in db.ClientUsers.AsNoTracking()
            join user in db.Users.AsNoTracking() on mapping.UserId equals user.Id
            where mapping.ClientId == clientId
            orderby mapping.LinkedAtUtc
            select new ClientUserResponse(mapping.UserId, user.DisplayName, user.Email,
                mapping.IsActive, mapping.LinkedAtUtc, mapping.RevokedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RevokeAsync(
        Guid workspaceId, Guid clientId, Guid userId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        await EnsureWorkspaceAdminAsync(workspaceId, actorId, cancellationToken);
        var mapping = await (
            from link in db.ClientUsers
            join client in db.Clients on link.ClientId equals client.Id
            where link.ClientId == clientId && link.UserId == userId && client.WorkspaceId == workspaceId
            select link).SingleOrDefaultAsync(cancellationToken);
        if (mapping is null) return false;
        if (!mapping.IsActive) return true;
        mapping.IsActive = false;
        mapping.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureWorkspaceAdminAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var role = await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Role).SingleOrDefaultAsync(cancellationToken);
        if (role is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Workspace owner or admin access is required.");
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }
}
