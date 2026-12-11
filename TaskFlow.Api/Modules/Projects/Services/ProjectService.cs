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
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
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
        var userId = RequireUser();
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) return null;
        EnsureWorkspaceAdmin(role, "Only workspace owners and admins can create projects.");

        var name = ValidateName(request.Name);
        var now = DateTime.UtcNow;
        var project = new Project
        {
            WorkspaceId = workspaceId, Name = name,
            Description = NormalizeDescription(request.Description),
            CreatedByUserId = userId, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.Projects.Add(project);
        db.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id, UserId = userId, Role = "Member", AddedAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(project);
    }

    public async Task<ProjectResponse?> UpdateAsync(
        Guid workspaceId, Guid projectId, UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) return null;
        EnsureWorkspaceAdmin(role, "Only workspace owners and admins can update projects.");
        var project = await db.Projects.SingleOrDefaultAsync(
            x => x.Id == projectId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (project is null) return null;
        project.Name = ValidateName(request.Name);
        project.Description = NormalizeDescription(request.Description);
        project.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(project);
    }

    public async Task<bool> SetArchivedAsync(
        Guid workspaceId, Guid projectId, bool archived, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) return false;
        EnsureWorkspaceAdmin(role, "Only workspace owners and admins can archive or restore projects.");
        var project = await db.Projects.SingleOrDefaultAsync(
            x => x.Id == projectId && x.WorkspaceId == workspaceId, cancellationToken);
        if (project is null) return false;
        if (archived)
        {
            if (project.Status == "archived") return true;
            project.Status = "archived";
            project.ArchivedAtUtc = DateTime.UtcNow;
        }
        else
        {
            if (project.Status == "active") return true;
            project.Status = "active";
            project.ArchivedAtUtc = null;
        }
        project.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> IsWorkspaceMemberAsync(Guid workspaceId, CancellationToken cancellationToken) =>
        currentUser.IsAuthenticated && currentUser.UserId is Guid userId &&
        await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken) is not null;

    private Task<string?> GetWorkspaceRoleAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken) =>
        (from member in db.WorkspaceMembers.AsNoTracking()
         join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
         where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
         select member.Role).SingleOrDefaultAsync(cancellationToken);

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }

    private static void EnsureWorkspaceAdmin(string role, string message)
    {
        if (role is not ("Owner" or "Admin")) throw new UnauthorizedAccessException(message);
    }

    private static string ValidateName(string name)
    {
        var value = name.Trim();
        if (value.Length is < 2 or > 160)
            throw new ArgumentException("Project name must be between 2 and 160 characters.", nameof(name));
        return value;
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private static ProjectResponse ToResponse(Project project) =>
        new(project.Id, project.WorkspaceId, project.Name, project.Description, project.Status,
            project.CreatedByUserId, project.CreatedAtUtc, project.UpdatedAtUtc);
}
