using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Modules.Clients.Services;

public sealed class ClientProjectAccessService(TaskFlowDbContext db, ICurrentUserService currentUser)
    : IClientProjectAccessService
{
    public async Task<IReadOnlyList<ClientProjectAccessResponse>?> ListAsync(
        Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (!await CanManageWorkspaceAsync(workspaceId, actorId, cancellationToken))
            throw new UnauthorizedAccessException();
        var clientExists = await db.Clients.AnyAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId, cancellationToken);
        if (!clientExists) return null;
        return await db.Set<ClientProjectAccess>().AsNoTracking()
            .Where(x => x.ClientId == clientId)
            .OrderByDescending(x => x.GrantedAtUtc)
            .Select(ToResponse())
            .ToListAsync(cancellationToken);
    }

    public async Task<ClientProjectAccessResponse?> GrantAsync(
        Guid workspaceId, Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (!await CanManageWorkspaceAsync(workspaceId, actorId, cancellationToken))
            throw new UnauthorizedAccessException();
        var client = await db.Clients.SingleOrDefaultAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId && x.Status != "archived", cancellationToken);
        if (client is null) return null;
        var project = await db.Projects.SingleOrDefaultAsync(
            x => x.Id == projectId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (project is null) throw new InvalidOperationException("The project must be active and belong to the same workspace as the client.");

        var access = await db.Set<ClientProjectAccess>().SingleOrDefaultAsync(
            x => x.ClientId == clientId && x.ProjectId == projectId, cancellationToken);
        var now = DateTime.UtcNow;
        if (access is null)
        {
            access = new ClientProjectAccess
            {
                ClientId = clientId, ProjectId = projectId, GrantedByUserId = actorId,
                GrantedAtUtc = now, IsActive = true
            };
            db.Set<ClientProjectAccess>().Add(access);
        }
        else if (!access.IsActive)
        {
            access.IsActive = true;
            access.RevokedAtUtc = null;
            access.GrantedByUserId = actorId;
            access.GrantedAtUtc = now;
        }
        else
        {
            throw new InvalidOperationException("Client already has access to this project.");
        }
        await db.SaveChangesAsync(cancellationToken);
        return new ClientProjectAccessResponse(access.Id, access.ClientId, access.ProjectId,
            access.GrantedByUserId, access.GrantedAtUtc, access.RevokedAtUtc, access.IsActive);
    }

    public async Task<bool> RevokeAsync(
        Guid workspaceId, Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (!await CanManageWorkspaceAsync(workspaceId, actorId, cancellationToken))
            throw new UnauthorizedAccessException();
        var access = await (
            from grant in db.Set<ClientProjectAccess>()
            join client in db.Clients on grant.ClientId equals client.Id
            join project in db.Projects on grant.ProjectId equals project.Id
            where grant.ClientId == clientId && grant.ProjectId == projectId &&
                  client.WorkspaceId == workspaceId && project.WorkspaceId == workspaceId
            select grant).SingleOrDefaultAsync(cancellationToken);
        if (access is null) return false;
        if (!access.IsActive) return true;
        access.IsActive = false;
        access.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> CanManageWorkspaceAsync(
        Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        var role = await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Role).SingleOrDefaultAsync(cancellationToken);
        return role is "Owner" or "Admin";
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }

    private static System.Linq.Expressions.Expression<Func<ClientProjectAccess, ClientProjectAccessResponse>> ToResponse() =>
        x => new ClientProjectAccessResponse(x.Id, x.ClientId, x.ProjectId, x.GrantedByUserId,
            x.GrantedAtUtc, x.RevokedAtUtc, x.IsActive);
}
