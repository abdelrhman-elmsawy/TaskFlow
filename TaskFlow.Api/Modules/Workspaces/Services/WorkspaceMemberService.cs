using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Workspaces.DTOs;

namespace TaskFlow.Api.Modules.Workspaces.Services;

public sealed class WorkspaceMemberService(TaskFlowDbContext db, ICurrentUserService currentUser)
    : IWorkspaceMemberService
{
    private static readonly HashSet<string> AssignableRoles = new(StringComparer.Ordinal)
        { "Admin", "Member", "Viewer" };

    public async Task<IReadOnlyList<WorkspaceMemberResponse>?> ListAsync(
        Guid workspaceId, CancellationToken cancellationToken)
    {
        if (!await IsMemberAsync(workspaceId, cancellationToken)) return null;
        return await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join user in db.Users.AsNoTracking() on member.UserId equals user.Id
            where member.WorkspaceId == workspaceId
            orderby member.JoinedAtUtc
            select new WorkspaceMemberResponse(member.UserId, user.DisplayName, user.Email,
                member.Role, member.JoinedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> UpdateRoleAsync(
        Guid workspaceId, Guid targetUserId, string role, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (actorId == targetUserId)
            throw new UnauthorizedAccessException("Members cannot change their own workspace role.");
        if (!AssignableRoles.Contains(role))
            throw new ArgumentException("Role must be Admin, Member, or Viewer.", nameof(role));

        var actorRole = await GetActorRoleAsync(workspaceId, actorId, cancellationToken);
        if (actorRole is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Workspace owner or admin access is required.");
        if (role == "Admin" && actorRole != "Owner")
            throw new UnauthorizedAccessException("Only the workspace owner can assign the Admin role.");

        var target = await db.WorkspaceMembers.SingleOrDefaultAsync(
            x => x.WorkspaceId == workspaceId && x.UserId == targetUserId, cancellationToken);
        if (target is null) return false;
        if (target.Role == "Owner")
            throw new InvalidOperationException("Workspace ownership can only change through an explicit ownership transfer.");
        target.Role = role;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RemoveAsync(
        Guid workspaceId, Guid targetUserId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (actorId == targetUserId)
            throw new UnauthorizedAccessException("Self-removal is not supported; transfer ownership or ask another admin.");
        var actorRole = await GetActorRoleAsync(workspaceId, actorId, cancellationToken);
        if (actorRole is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Workspace owner or admin access is required.");

        var target = await db.WorkspaceMembers.SingleOrDefaultAsync(
            x => x.WorkspaceId == workspaceId && x.UserId == targetUserId, cancellationToken);
        if (target is null) return false;
        if (target.Role == "Owner")
            throw new InvalidOperationException("The workspace owner cannot be removed before an ownership transfer.");

        var projectIds = await db.Projects.Where(x => x.WorkspaceId == workspaceId)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        var projectMemberships = await db.ProjectMembers
            .Where(x => projectIds.Contains(x.ProjectId) && x.UserId == targetUserId)
            .ToListAsync(cancellationToken);
        db.ProjectMembers.RemoveRange(projectMemberships);
        db.WorkspaceMembers.Remove(target);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> IsMemberAsync(Guid workspaceId, CancellationToken cancellationToken) =>
        currentUser.IsAuthenticated && currentUser.UserId is Guid userId &&
        await (from member in db.WorkspaceMembers
               join workspace in db.Workspaces on member.WorkspaceId equals workspace.Id
               where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
               select member.Id).AnyAsync(cancellationToken);

    private async Task<string?> GetActorRoleAsync(Guid workspaceId, Guid actorId, CancellationToken cancellationToken) =>
        await (from member in db.WorkspaceMembers
               join workspace in db.Workspaces on member.WorkspaceId equals workspace.Id
               where member.WorkspaceId == workspaceId && member.UserId == actorId && !workspace.IsArchived
               select member.Role).SingleOrDefaultAsync(cancellationToken);

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }
}
