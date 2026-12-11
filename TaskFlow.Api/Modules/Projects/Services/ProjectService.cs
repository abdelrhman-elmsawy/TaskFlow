using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Projects.DTOs;
using TaskFlow.Api.Modules.Projects.Entities;

namespace TaskFlow.Api.Modules.Projects.Services;

public sealed class ProjectService(TaskFlowDbContext db, ICurrentUserService currentUser) : IProjectService
{
    public async Task<IReadOnlyList<ProjectResponse>?> ListAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (!await IsWorkspaceMemberAsync(workspaceId, cancellationToken)) return null;
        var userId = currentUser.UserId!.Value;
        var role = await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Role).SingleAsync(cancellationToken);
        var query = db.Projects.AsNoTracking().Where(x => x.WorkspaceId == workspaceId && x.Status == "active");
        if (role is not ("Owner" or "Admin"))
            query = query.Where(project => db.ProjectMembers.Any(member =>
                member.ProjectId == project.Id && member.UserId == userId));
        return await query.OrderBy(x => x.Name)
            .Select(x => new ProjectResponse(x.Id, x.WorkspaceId, x.Name, x.Description,
                x.Status, x.CreatedByUserId, x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectResponse?> CreateAsync(Guid workspaceId, CreateProjectRequest request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (!currentUser.IsAuthenticated || userId is null) throw new UnauthorizedAccessException();
        var role = await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Role).SingleOrDefaultAsync(cancellationToken);
        if (role is null) return null;
        if (role is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Only workspace owners and admins can create projects.");

        var name = request.Name.Trim();
        if (name.Length is < 2 or > 160)
            throw new ArgumentException("Project name must be between 2 and 160 characters.", nameof(request));
        var now = DateTime.UtcNow;
        var project = new Project
        {
            WorkspaceId = workspaceId, Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            CreatedByUserId = userId.Value, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.Projects.Add(project);
        db.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id, UserId = userId.Value, Role = "Member", AddedAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        return new ProjectResponse(project.Id, project.WorkspaceId, project.Name, project.Description,
            project.Status, project.CreatedByUserId, project.CreatedAtUtc, project.UpdatedAtUtc);
    }

    private async Task<bool> IsWorkspaceMemberAsync(Guid workspaceId, CancellationToken cancellationToken) =>
        currentUser.IsAuthenticated && currentUser.UserId is Guid userId &&
        await (from member in db.WorkspaceMembers
               join workspace in db.Workspaces on member.WorkspaceId equals workspace.Id
               where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
               select member.Id).AnyAsync(cancellationToken);
}
