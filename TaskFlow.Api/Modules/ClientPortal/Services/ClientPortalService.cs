using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.ClientPortal.DTOs;

namespace TaskFlow.Api.Modules.ClientPortal.Services;

public sealed class ClientPortalService(
    TaskFlowDbContext db,
    ICurrentUserService currentUser,
    IPrivateFileStorage storage) : IClientPortalService
{
    public async Task<IReadOnlyList<ClientPortalClientResponse>> ListClientsAsync(CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        return await (
            from mapping in db.ClientUsers.AsNoTracking()
            join client in db.Clients.AsNoTracking() on mapping.ClientId equals client.Id
            where mapping.UserId == userId && mapping.IsActive && client.Status == "active"
            orderby client.Name
            select new ClientPortalClientResponse(client.Id, client.Name, client.Company))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClientPortalChangeRequestResponse>?> ListChangeRequestsAsync(
        Guid clientId, Guid projectId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (!await CanAccessProjectAsync(clientId, projectId, userId, cancellationToken)) return null;
        var deliverableIsVisible = await db.Deliverables.AsNoTracking().AnyAsync(
            x => x.Id == deliverableId && x.ClientId == clientId && x.ProjectId == projectId &&
                 x.PublishedAtUtc != null &&
                 (x.Status == "published" || x.Status == "approved" ||
                  x.Status == "changes-requested" || x.Status == "rejected"),
            cancellationToken);
        if (!deliverableIsVisible) return null;
        return await (
            from request in db.ChangeRequests.AsNoTracking()
            join version in db.DeliverableVersions.AsNoTracking()
                on request.DeliverableVersionId equals version.Id
            where version.DeliverableId == deliverableId && version.PublishedAtUtc != null
            orderby request.CreatedAtUtc descending
            select new ClientPortalChangeRequestResponse(
                request.Id, request.DeliverableVersionId, request.Description,
                request.Status, request.CreatedAtUtc, request.ResolvedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClientPortalActivityResponse>?> ListActivityAsync(
        Guid clientId, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize)
            throw new ArgumentException("Page must be positive and pageSize must be between 1 and 100.");
        var userId = RequireUser();
        if (!await CanAccessClientAsync(clientId, userId, cancellationToken)) return null;
        return await (
            from activity in db.ClientActivityEvents.AsNoTracking()
            join mapping in db.ClientUsers.AsNoTracking() on activity.ClientId equals mapping.ClientId
            join client in db.Clients.AsNoTracking() on activity.ClientId equals client.Id
            join grant in db.ClientProjectAccesses.AsNoTracking()
                on new { activity.ClientId, ProjectId = activity.ProjectId ?? Guid.Empty }
                equals new { grant.ClientId, grant.ProjectId }
            join project in db.Projects.AsNoTracking() on grant.ProjectId equals project.Id
            where activity.ClientId == clientId && activity.ProjectId != null &&
                  mapping.UserId == userId && mapping.IsActive && client.Status == "active" &&
                  grant.IsActive && project.Status == "active" && client.WorkspaceId == project.WorkspaceId &&
                  (activity.Action == "DeliverablePublished" || activity.Action == "DeliverableApproved" ||
                   activity.Action == "DeliverableChangesRequested" || activity.Action == "DeliverableRejected")
            orderby activity.OccurredAtUtc descending
            select new ClientPortalActivityResponse(
                activity.Action,
                activity.Action == "DeliverablePublished" ? "A deliverable was published" :
                activity.Action == "DeliverableApproved" ? "A deliverable was approved" :
                activity.Action == "DeliverableChangesRequested" ? "Changes were requested on a deliverable" :
                "A deliverable was rejected",
                activity.OccurredAtUtc))
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClientPortalProjectResponse>?> ListProjectsAsync(
        Guid clientId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (!await CanAccessClientAsync(clientId, userId, cancellationToken)) return null;
        return await (
            from grant in db.ClientProjectAccesses.AsNoTracking()
            join client in db.Clients.AsNoTracking() on grant.ClientId equals client.Id
            join project in db.Projects.AsNoTracking() on grant.ProjectId equals project.Id
            where grant.ClientId == clientId && grant.IsActive && client.Status == "active" &&
                  project.Status == "active" && client.WorkspaceId == project.WorkspaceId
            orderby project.Name
            select new ClientPortalProjectResponse(
                client.Id, client.Name, project.Id, project.Name, project.Description, project.UpdatedAtUtc,
                db.Deliverables.Count(d => d.ClientId == clientId && d.ProjectId == project.Id &&
                    (d.Status == "published" || d.Status == "approved" || d.Status == "changes-requested" || d.Status == "rejected") && d.PublishedAtUtc != null)))
            .ToListAsync(cancellationToken);
    }

    public async Task<ClientPortalProjectResponse?> GetProjectAsync(
        Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (!await CanAccessProjectAsync(clientId, projectId, userId, cancellationToken)) return null;
        return await (
            from grant in db.ClientProjectAccesses.AsNoTracking()
            join client in db.Clients.AsNoTracking() on grant.ClientId equals client.Id
            join project in db.Projects.AsNoTracking() on grant.ProjectId equals project.Id
            where grant.ClientId == clientId && grant.ProjectId == projectId && grant.IsActive &&
                  client.Status == "active" && project.Status == "active" && client.WorkspaceId == project.WorkspaceId
            select new ClientPortalProjectResponse(
                client.Id, client.Name, project.Id, project.Name, project.Description, project.UpdatedAtUtc,
                db.Deliverables.Count(d => d.ClientId == clientId && d.ProjectId == project.Id &&
                    (d.Status == "published" || d.Status == "approved" || d.Status == "changes-requested" || d.Status == "rejected") && d.PublishedAtUtc != null)))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClientPortalDeliverableResponse>?> ListDeliverablesAsync(
        Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (!await CanAccessProjectAsync(clientId, projectId, userId, cancellationToken)) return null;
        var deliverables = await db.Deliverables.AsNoTracking()
            .Where(x => x.ClientId == clientId && x.ProjectId == projectId &&
                        (x.Status == "published" || x.Status == "approved" || x.Status == "changes-requested" || x.Status == "rejected") && x.PublishedAtUtc != null)
            .OrderByDescending(x => x.PublishedAtUtc)
            .Select(x => new
            {
                x.Id, x.ProjectId, x.Title, x.Description, x.Status, PublishedAtUtc = x.PublishedAtUtc!.Value
            }).ToListAsync(cancellationToken);
        var ids = deliverables.Select(x => x.Id).ToArray();
        var versions = await db.DeliverableVersions.AsNoTracking()
            .Where(x => ids.Contains(x.DeliverableId) && x.PublishedAtUtc != null)
            .OrderByDescending(x => x.VersionNumber)
            .Select(x => new
            {
                x.Id, x.DeliverableId, x.VersionNumber, x.OriginalFileName, x.ContentType,
                x.SizeBytes, PublishedAtUtc = x.PublishedAtUtc!.Value
            }).ToListAsync(cancellationToken);

        return deliverables.Select(d => new ClientPortalDeliverableResponse(
            d.Id, d.ProjectId, d.Title, d.Description, d.Status, d.PublishedAtUtc,
            versions.Where(v => v.DeliverableId == d.Id)
                .Select(v => new ClientPortalVersionResponse(v.Id, v.VersionNumber,
                    v.OriginalFileName, v.ContentType, v.SizeBytes, v.PublishedAtUtc))
                .ToArray())).ToArray();
    }

    public async Task<ClientPortalDeliverableResponse?> GetDeliverableAsync(
        Guid clientId, Guid projectId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (!await CanAccessProjectAsync(clientId, projectId, userId, cancellationToken)) return null;
        var deliverable = await db.Deliverables.AsNoTracking()
            .Where(x => x.Id == deliverableId && x.ClientId == clientId && x.ProjectId == projectId &&
                        (x.Status == "published" || x.Status == "approved" || x.Status == "changes-requested" || x.Status == "rejected") && x.PublishedAtUtc != null)
            .Select(x => new
            {
                x.Id, x.ProjectId, x.Title, x.Description, x.Status, PublishedAtUtc = x.PublishedAtUtc!.Value
            }).SingleOrDefaultAsync(cancellationToken);
        if (deliverable is null) return null;
        var versions = await db.DeliverableVersions.AsNoTracking()
            .Where(x => x.DeliverableId == deliverableId && x.PublishedAtUtc != null)
            .OrderByDescending(x => x.VersionNumber)
            .Select(x => new ClientPortalVersionResponse(x.Id, x.VersionNumber,
                x.OriginalFileName, x.ContentType, x.SizeBytes, x.PublishedAtUtc!.Value))
            .ToListAsync(cancellationToken);
        return new ClientPortalDeliverableResponse(deliverable.Id, deliverable.ProjectId,
            deliverable.Title, deliverable.Description, deliverable.Status, deliverable.PublishedAtUtc, versions);
    }

    public async Task<ClientPortalDownload?> DownloadVersionAsync(
        Guid clientId, Guid projectId, Guid deliverableId, Guid versionId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        if (!await CanAccessProjectAsync(clientId, projectId, userId, cancellationToken)) return null;
        var version = await (
            from file in db.DeliverableVersions.AsNoTracking()
            join deliverable in db.Deliverables.AsNoTracking() on file.DeliverableId equals deliverable.Id
            where file.Id == versionId && file.DeliverableId == deliverableId &&
                  deliverable.ClientId == clientId && deliverable.ProjectId == projectId &&
                  (deliverable.Status == "published" || deliverable.Status == "approved" || deliverable.Status == "changes-requested" || deliverable.Status == "rejected") && deliverable.PublishedAtUtc != null &&
                  file.PublishedAtUtc != null
            select file).SingleOrDefaultAsync(cancellationToken);
        if (version is null) return null;
        var stream = await storage.OpenReadAsync(version.StorageKey, cancellationToken);
        return stream is null ? null : new ClientPortalDownload(stream, version.OriginalFileName, version.ContentType);
    }

    private async Task<bool> CanAccessClientAsync(Guid clientId, Guid userId, CancellationToken cancellationToken) =>
        await (from mapping in db.ClientUsers.AsNoTracking()
               join client in db.Clients.AsNoTracking() on mapping.ClientId equals client.Id
               where mapping.ClientId == clientId && mapping.UserId == userId && mapping.IsActive &&
                     client.Status == "active"
               select mapping.Id).AnyAsync(cancellationToken);

    private async Task<bool> CanAccessProjectAsync(
        Guid clientId, Guid projectId, Guid userId, CancellationToken cancellationToken) =>
        await (from mapping in db.ClientUsers.AsNoTracking()
               join client in db.Clients.AsNoTracking() on mapping.ClientId equals client.Id
               join grant in db.ClientProjectAccesses.AsNoTracking() on client.Id equals grant.ClientId
               join project in db.Projects.AsNoTracking() on grant.ProjectId equals project.Id
               where mapping.ClientId == clientId && mapping.UserId == userId && mapping.IsActive &&
                     client.Status == "active" && grant.ProjectId == projectId && grant.IsActive &&
                     project.Status == "active" && client.WorkspaceId == project.WorkspaceId
               select mapping.Id).AnyAsync(cancellationToken);

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated client user is required.");
        return userId;
    }
}
