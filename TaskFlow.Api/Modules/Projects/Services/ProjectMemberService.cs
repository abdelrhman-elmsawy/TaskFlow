using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Projects.DTOs;
using TaskFlow.Api.Modules.Projects.Entities;

namespace TaskFlow.Api.Modules.Projects.Services;

public sealed class ProjectMemberService(TaskFlowDbContext db, ICurrentUserService currentUser)
    : IProjectMemberService
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal) { "Member", "Viewer" };

    public async Task<IReadOnlyList<ProjectMemberResponse>?> ListAsync(
        Guid workspaceId, Guid projectId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(
            x => x.Id == projectId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (project is null) return null;
        var workspaceRole = await GetWorkspaceRoleAsync(workspaceId, actorId, cancellationToken);
        if (workspaceRole is null) return null;
        var canManageWorkspace = workspaceRole is "Owner" or "Admin";
        var isProjectMember = await db.ProjectMembers.AnyAsync(
            x => x.ProjectId == projectId && x.UserId == actorId, cancellationToken);
        if (!canManageWorkspace && !isProjectMember) throw new UnauthorizedAccessException();

        return await (
            from member in db.ProjectMembers.AsNoTracking()
            join user in db.Users.AsNoTracking() on member.UserId equals user.Id
            where member.ProjectId == projectId
            orderby member.AddedAtUtc
            select new ProjectMemberResponse(member.UserId, user.DisplayName, user.Email,
                member.Role, member.AddedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AddAsync(
        Guid workspaceId, Guid projectId, Guid targetUserId, string role, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (targetUserId == Guid.Empty)
            throw new ArgumentException("A valid workspace member user ID is required.", nameof(targetUserId));
        if (!AllowedRoles.Contains(role))
            throw new ArgumentException("Project member role must be Member or Viewer.", nameof(role));
        if (!await CanManageProjectAsync(workspaceId, projectId, actorId, cancellationToken))
            return false;
        var targetIsWorkspaceMember = await db.WorkspaceMembers.AnyAsync(
            x => x.WorkspaceId == workspaceId && x.UserId == targetUserId, cancellationToken);
        if (!targetIsWorkspaceMember)
            throw new InvalidOperationException("Project members must first belong to the owning workspace.");
        if (await db.ProjectMembers.AnyAsync(
            x => x.ProjectId == projectId && x.UserId == targetUserId, cancellationToken))
            throw new InvalidOperationException("The user is already a project member.");

        db.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = projectId, UserId = targetUserId, Role = role, AddedAtUtc = DateTime.UtcNow
        });
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) { throw new InvalidOperationException("Project membership could not be created.", ex); }
        return true;
    }

    public async Task<bool> RemoveAsync(
        Guid workspaceId, Guid projectId, Guid targetUserId, CancellationToken cancellationToken)
    {
        var actorId = RequireUser();
        if (!await CanManageProjectAsync(workspaceId, projectId, actorId, cancellationToken))
            return false;
        var member = await db.ProjectMembers.SingleOrDefaultAsync(
            x => x.ProjectId == projectId && x.UserId == targetUserId, cancellationToken);
        if (member is null) return false;
        db.ProjectMembers.Remove(member);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> CanManageProjectAsync(
        Guid workspaceId, Guid projectId, Guid actorId, CancellationToken cancellationToken)
    {
        var projectExists = await db.Projects.AnyAsync(
            x => x.Id == projectId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (!projectExists) return false;
        var role = await GetWorkspaceRoleAsync(workspaceId, actorId, cancellationToken);
        if (role is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Workspace owner or admin access is required.");
        return true;
    }

    private Task<string?> GetWorkspaceRoleAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken) =>
        (from member in db.WorkspaceMembers
         join workspace in db.Workspaces on member.WorkspaceId equals workspace.Id
         where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
         select member.Role).SingleOrDefaultAsync(cancellationToken);

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }
}
