using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Workspaces.DTOs;
using TaskFlow.Api.Modules.Workspaces.Entities;

namespace TaskFlow.Api.Modules.Workspaces.Services;

public sealed class WorkspaceService(TaskFlowDbContext db, ICurrentUserService currentUser) : IWorkspaceService
{
    public async Task<IReadOnlyList<WorkspaceResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        return await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.UserId == userId && !workspace.IsArchived
            orderby workspace.Name
            select new WorkspaceResponse(workspace.Id, workspace.Name, workspace.Slug,
                workspace.OwnerUserId, member.Role, workspace.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkspaceResponse> CreateAsync(string name, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var normalizedName = name.Trim();
        if (normalizedName.Length is < 2 or > 120)
            throw new ArgumentException("Workspace name must be between 2 and 120 characters.", nameof(name));

        var slugBase = Regex.Replace(normalizedName.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (slugBase.Length == 0) slugBase = "workspace";
        var slug = slugBase.Length > 65 ? slugBase[..65] : slugBase;
        if (await db.Workspaces.AnyAsync(x => x.Slug == slug, cancellationToken))
            slug = $"{slug}-{Guid.NewGuid():N}"[..Math.Min(slug.Length + 9, 80)];

        var now = DateTime.UtcNow;
        var workspace = new Workspace
        {
            Name = normalizedName, Slug = slug, OwnerUserId = userId,
            CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.Workspaces.Add(workspace);
        db.WorkspaceMembers.Add(new WorkspaceMember
        {
            WorkspaceId = workspace.Id, UserId = userId, Role = "Owner", JoinedAtUtc = now
        });

        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) { throw new InvalidOperationException("Workspace could not be created; its name may already be in use.", ex); }

        return new WorkspaceResponse(workspace.Id, workspace.Name, workspace.Slug,
            workspace.OwnerUserId, "Owner", workspace.CreatedAtUtc);
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated user is required.");
        return userId;
    }
}
