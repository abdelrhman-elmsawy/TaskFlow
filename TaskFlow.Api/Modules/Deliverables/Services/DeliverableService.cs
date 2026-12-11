using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common.Files;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Deliverables.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Deliverables.Entities;

namespace TaskFlow.Api.Modules.Deliverables.Services;

public sealed class DeliverableService(
    TaskFlowDbContext db,
    ICurrentUserService currentUser,
    IPrivateFileStorage storage) : IDeliverableService
{
    private const long MaxUploadBytes = 50L * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            [".zip"] = "application/zip",
            [".txt"] = "text/plain"
        };

    public async Task<DeliverableListResponse?> ListAsync(
        Guid workspaceId, Guid clientId, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize)
            throw new ArgumentException("Page must be positive and pageSize must be between 1 and 100.");
        var userId = RequireUser();
        if (!await CanReadClientAsync(workspaceId, clientId, userId, cancellationToken)) return null;

        var query = from deliverable in db.Deliverables.AsNoTracking()
                    join project in db.Projects.AsNoTracking() on deliverable.ProjectId equals project.Id
                    where deliverable.ClientId == clientId && project.WorkspaceId == workspaceId
                    select deliverable;
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is not ("Owner" or "Admin"))
            query = query.Where(d => db.ProjectMembers.Any(m => m.ProjectId == d.ProjectId &&
                m.UserId == userId && (m.Role == "Member" || m.Role == "Viewer")));
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.UpdatedAtUtc).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ToResponse()).ToListAsync(cancellationToken);
        return new DeliverableListResponse(items, total, page, pageSize);
    }

    public async Task<DeliverableResponse?> CreateAsync(
        Guid workspaceId, Guid clientId, CreateDeliverableRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) return null;
        var project = await db.Projects.SingleOrDefaultAsync(
            x => x.Id == request.ProjectId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (project is null) return null;
        await EnsureProjectWriter(role, request.ProjectId, userId, cancellationToken);
        var clientIsActive = await db.Clients.AnyAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId && x.Status == "active", cancellationToken);
        if (!clientIsActive) return null;
        var grantExists = await db.ClientProjectAccesses.AnyAsync(
            x => x.ClientId == clientId && x.ProjectId == request.ProjectId && x.IsActive, cancellationToken);
        if (!grantExists) throw new UnauthorizedAccessException("The client has not been granted access to this project.");

        var now = DateTime.UtcNow;
        var entity = new Deliverable
        {
            ClientId = clientId, ProjectId = request.ProjectId, Title = ValidateTitle(request.Title),
            Description = NormalizeText(request.Description), InternalNotes = NormalizeText(request.InternalNotes),
            Status = "draft", CreatedByUserId = userId, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.Deliverables.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(entity);
    }

    public async Task<DeliverableResponse?> GetAsync(
        Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return null;
        if (!await CanReadProjectAsync(workspaceId, entity.ProjectId, userId, cancellationToken))
            throw new UnauthorizedAccessException();
        return ToResponse(entity);
    }

    public async Task<DeliverableResponse?> UpdateAsync(
        Guid workspaceId, Guid deliverableId, UpdateDeliverableRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return null;
        await EnsureCanWriteProjectAsync(workspaceId, entity.ProjectId, userId, cancellationToken);
        if (entity.Status != "draft")
            throw new InvalidOperationException("Only draft deliverables can be edited.");
        entity.Title = ValidateTitle(request.Title);
        entity.Description = NormalizeText(request.Description);
        entity.InternalNotes = NormalizeText(request.InternalNotes);
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(entity);
    }

    public async Task<DeliverableVersionResponse?> UploadVersionAsync(
        Guid workspaceId, Guid deliverableId, Stream content, string fileName, string contentType,
        CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return null;
        await EnsureCanWriteProjectAsync(workspaceId, entity.ProjectId, userId, cancellationToken);
        if (entity.Status is not ("draft" or "changes-requested" or "rejected"))
            throw new InvalidOperationException("A new version can only be uploaded to a draft or changes-requested deliverable.");

        var safeName = Path.GetFileName(fileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(safeName) || safeName.Length > 255 || safeName.Any(char.IsControl))
            throw new ArgumentException("Invalid file name.", nameof(fileName));
        var extension = Path.GetExtension(safeName);
        if (!AllowedTypes.TryGetValue(extension, out var expectedType) ||
            !string.Equals(expectedType, contentType, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("File type is not allowed or does not match its extension.", nameof(contentType));
        ValidateFileSignature(content, extension);

        var stored = await storage.SaveAsync(content, MaxUploadBytes, cancellationToken);
        try
        {
            var currentMax = await db.DeliverableVersions
                .Where(x => x.DeliverableId == entity.Id)
                .Select(x => (int?)x.VersionNumber).MaxAsync(cancellationToken) ?? 0;
            if (currentMax == int.MaxValue)
                throw new InvalidOperationException("The deliverable version sequence is exhausted.");
            var version = new DeliverableVersion
            {
                DeliverableId = entity.Id, VersionNumber = currentMax + 1, StorageKey = stored.StorageKey,
                OriginalFileName = safeName, ContentType = expectedType, SizeBytes = stored.SizeBytes,
                Sha256 = stored.Sha256, UploadedByUserId = userId, CreatedAtUtc = DateTime.UtcNow
            };
            db.DeliverableVersions.Add(version);
            entity.Status = "draft";
            entity.PublishedAtUtc = null;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return ToVersionResponse(version);
        }
        catch
        {
            await storage.DeleteAsync(stored.StorageKey, CancellationToken.None);
            throw;
        }
    }

    public async Task<IReadOnlyList<DeliverableVersionResponse>?> ListVersionsAsync(
        Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return null;
        if (!await CanReadProjectAsync(workspaceId, entity.ProjectId, userId, cancellationToken))
            throw new UnauthorizedAccessException();
        return await db.DeliverableVersions.AsNoTracking().Where(x => x.DeliverableId == deliverableId)
            .OrderByDescending(x => x.VersionNumber).Select(ToVersionResponse()).ToListAsync(cancellationToken);
    }

    public async Task<DeliverableDownload?> DownloadVersionAsync(
        Guid workspaceId, Guid deliverableId, Guid versionId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return null;
        if (!await CanReadProjectAsync(workspaceId, entity.ProjectId, userId, cancellationToken))
            throw new UnauthorizedAccessException();
        var version = await db.DeliverableVersions.SingleOrDefaultAsync(
            x => x.Id == versionId && x.DeliverableId == deliverableId, cancellationToken);
        if (version is null) return null;
        var stream = await storage.OpenReadAsync(version.StorageKey, cancellationToken);
        return stream is null ? null : new DeliverableDownload(stream, version.OriginalFileName, version.ContentType);
    }

    public async Task<bool> SubmitAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return false;
        await EnsureCanWriteProjectAsync(workspaceId, entity.ProjectId, userId, cancellationToken);
        if (entity.Status is not ("draft" or "changes-requested" or "rejected"))
            throw new InvalidOperationException("Only draft or changes-requested deliverables can be submitted.");
        if (!await db.DeliverableVersions.AnyAsync(x => x.DeliverableId == deliverableId, cancellationToken))
            throw new InvalidOperationException("At least one file version is required before submission.");
        entity.Status = "submitted";
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> PublishAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var entity = await FindDeliverableAsync(workspaceId, deliverableId, cancellationToken);
        if (entity is null) return false;
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is not ("Owner" or "Admin"))
            throw new UnauthorizedAccessException("Only workspace owners and admins can publish deliverables.");
        if (entity.Status != "submitted")
            throw new InvalidOperationException("Only submitted deliverables can be published.");
        if (!await db.ClientProjectAccesses.AnyAsync(
            x => x.ClientId == entity.ClientId && x.ProjectId == entity.ProjectId && x.IsActive, cancellationToken))
            throw new InvalidOperationException("Client project access was revoked; publication is blocked.");
        var latest = await db.DeliverableVersions
            .Where(x => x.DeliverableId == deliverableId)
            .OrderByDescending(x => x.VersionNumber).FirstOrDefaultAsync(cancellationToken);
        if (latest is null) throw new InvalidOperationException("A file version is required before publication.");
        var now = DateTime.UtcNow;
        latest.PublishedAtUtc = now;
        entity.Status = "published";
        entity.PublishedAtUtc = now;
        entity.UpdatedAtUtc = now;
        AddActivityEvent(workspaceId, entity, userId, "DeliverablePublished",
            new { deliverableId = entity.Id, projectId = entity.ProjectId, versionId = latest.Id, versionNumber = latest.VersionNumber });
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<Deliverable?> FindDeliverableAsync(
        Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken) =>
        await (from deliverable in db.Deliverables
               join project in db.Projects on deliverable.ProjectId equals project.Id
               where deliverable.Id == deliverableId && project.WorkspaceId == workspaceId
               select deliverable).SingleOrDefaultAsync(cancellationToken);

    private async Task<bool> CanReadClientAsync(
        Guid workspaceId, Guid clientId, Guid userId, CancellationToken cancellationToken)
    {
        var clientExists = await db.Clients.AnyAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId, cancellationToken);
        return clientExists && await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken) is not null;
    }

    private async Task<bool> CanReadProjectAsync(
        Guid workspaceId, Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) return false;
        if (role is "Owner" or "Admin") return true;
        return await db.ProjectMembers.AnyAsync(
            x => x.ProjectId == projectId && x.UserId == userId && (x.Role == "Member" || x.Role == "Viewer"),
            cancellationToken);
    }

    private async Task EnsureCanWriteProjectAsync(
        Guid workspaceId, Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        var role = await GetWorkspaceRoleAsync(workspaceId, userId, cancellationToken);
        if (role is null) throw new UnauthorizedAccessException("Workspace membership is required.");
        await EnsureProjectWriter(role, projectId, userId, cancellationToken);
    }

    private async Task EnsureProjectWriter(
        string workspaceRole, Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        if (workspaceRole is "Owner" or "Admin") return;
        var projectRole = await db.ProjectMembers.Where(
            x => x.ProjectId == projectId && x.UserId == userId)
            .Select(x => x.Role).SingleOrDefaultAsync(cancellationToken);
        if (projectRole != "Member")
            throw new UnauthorizedAccessException("Project member write access is required.");
    }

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

    private static void ValidateFileSignature(Stream content, string extension)
    {
        if (!content.CanSeek) throw new ArgumentException("Upload stream must support seeking.", nameof(content));
        var originalPosition = content.Position;
        Span<byte> header = stackalloc byte[8];
        var read = content.Read(header);
        content.Position = originalPosition;
        var valid = extension.ToLowerInvariant() switch
        {
            ".pdf" => read >= 5 && header[..5].SequenceEqual("%PDF-"u8),
            ".png" => read >= 8 && header.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".zip" or ".docx" or ".xlsx" or ".pptx" =>
                read >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
            ".txt" => read > 0 && !header[..read].Contains((byte)0),
            _ => false
        };
        if (!valid) throw new ArgumentException("File content does not match its declared type.", nameof(content));
        if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".pptx", StringComparison.OrdinalIgnoreCase))
        {
            using var archive = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var requiredEntry = extension.ToLowerInvariant() switch
            {
                ".docx" => "word/document.xml",
                ".xlsx" => "xl/workbook.xml",
                ".pptx" => "ppt/presentation.xml",
                _ => string.Empty
            };
            if (!archive.Entries.Any(x => string.Equals(x.FullName, requiredEntry, StringComparison.Ordinal)))
                throw new ArgumentException("Office document package is invalid.", nameof(content));
            content.Position = originalPosition;
        }
    }

    private void AddActivityEvent(Guid workspaceId, Deliverable deliverable, Guid actorId, string action, object metadata)
    {
        db.ClientActivityEvents.Add(new ClientActivityEvent
        {
            WorkspaceId = workspaceId, ClientId = deliverable.ClientId, ProjectId = deliverable.ProjectId,
            ActorUserId = actorId, Action = action, MetadataJson = JsonSerializer.Serialize(metadata),
            OccurredAtUtc = DateTime.UtcNow
        });
    }

    private static string ValidateTitle(string title)
    {
        var value = title.Trim();
        if (value.Length is < 2 or > 180)
            throw new ArgumentException("Deliverable title must be between 2 and 180 characters.", nameof(title));
        return value;
    }

    private static string? NormalizeText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static System.Linq.Expressions.Expression<Func<Deliverable, DeliverableResponse>> ToResponse() =>
        x => new DeliverableResponse(x.Id, x.ClientId, x.ProjectId, x.Title, x.Description, x.InternalNotes,
            x.Status, x.CreatedByUserId, x.CreatedAtUtc, x.UpdatedAtUtc, x.PublishedAtUtc);

    private static System.Linq.Expressions.Expression<Func<DeliverableVersion, DeliverableVersionResponse>> ToVersionResponse() =>
        x => new DeliverableVersionResponse(x.Id, x.VersionNumber, x.OriginalFileName, x.ContentType,
            x.SizeBytes, x.Sha256, x.UploadedByUserId, x.CreatedAtUtc, x.PublishedAtUtc);

    private static DeliverableResponse ToResponse(Deliverable x) =>
        new(x.Id, x.ClientId, x.ProjectId, x.Title, x.Description, x.InternalNotes,
            x.Status, x.CreatedByUserId, x.CreatedAtUtc, x.UpdatedAtUtc, x.PublishedAtUtc);

    private static DeliverableVersionResponse ToVersionResponse(DeliverableVersion x) =>
        new(x.Id, x.VersionNumber, x.OriginalFileName, x.ContentType, x.SizeBytes,
            x.Sha256, x.UploadedByUserId, x.CreatedAtUtc, x.PublishedAtUtc);
}
