using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Deliverables.DTOs;

namespace TaskFlow.Api.Modules.Deliverables.Services;

public sealed class ChangeRequestService(TaskFlowDbContext db, ICurrentUserService currentUser)
    : IChangeRequestService
{
    public async Task<IReadOnlyList<ChangeRequestResponse>?> ListAsync(
        Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var deliverable = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (deliverable is null) return null;
        if (!await CanReadProjectAsync(workspaceId, deliverable.ProjectId, userId, cancellationToken))
            throw new UnauthorizedAccessException();
        return await (
            from request in db.ChangeRequests.AsNoTracking()
            join version in db.DeliverableVersions.AsNoTracking() on request.DeliverableVersionId equals version.Id
            where version.DeliverableId == deliverableId
            orderby request.CreatedAtUtc descending
            select new ChangeRequestResponse(request.Id, request.DeliverableVersionId,
                request.Description, request.Status, request.CreatedByUserId,
                request.CreatedAtUtc, request.ResolvedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> UpdateStatusAsync(
        Guid workspaceId, Guid deliverableId, Guid changeRequestId, string status,
        CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        status = status?.Trim() ?? string.Empty;
        if (status is not ("resolved" or "rejected"))
            throw new ArgumentException("Change request status must be resolved or rejected.", nameof(status));
        var deliverable = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (deliverable is null) return false;
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) throw new UnauthorizedAccessException();
        if (role is not ("Owner" or "Admin"))
        {
            var projectRole = await db.ProjectMembers.Where(
                x => x.ProjectId == deliverable.ProjectId && x.UserId == userId)
                .Select(x => x.Role).SingleOrDefaultAsync(cancellationToken);
            if (projectRole != "Member") throw new UnauthorizedAccessException();
        }

        var request = await (
            from item in db.ChangeRequests
            join version in db.DeliverableVersions on item.DeliverableVersionId equals version.Id
            where item.Id == changeRequestId && version.DeliverableId == deliverableId
            select item).SingleOrDefaultAsync(cancellationToken);
        if (request is null) return false;
        if (request.Status != "open")
        {
            if (request.Status == status) return true;
            throw new InvalidOperationException("Only open change requests can transition to a final state.");
        }
        request.Status = status;
        request.ResolvedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<TaskFlow.Api.Modules.Deliverables.Entities.Deliverable?> FindDeliverableAsync(
        Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken) =>
        (from deliverable in db.Deliverables
         join project in db.Projects on deliverable.ProjectId equals project.Id
         where deliverable.Id == deliverableId && project.WorkspaceId == workspaceId
         select deliverable).SingleOrDefaultAsync(cancellationToken);

    private Task<string?> GetWorkspaceRoleAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken) =>
        (from member in db.WorkspaceMembers.AsNoTracking()
         join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
         where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
         select member.Role).SingleOrDefaultAsync(cancellationToken);

    private async Task<bool> CanReadProjectAsync(
        Guid workspaceId, Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) return false;
        if (role is "Owner" or "Admin") return true;
        return await db.ProjectMembers.AnyAsync(
            x => x.ProjectId == projectId && x.UserId == userId &&
                 (x.Role == "Member" || x.Role == "Viewer"), cancellationToken);
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated workspace user is required.");
        return userId;
    }
}
