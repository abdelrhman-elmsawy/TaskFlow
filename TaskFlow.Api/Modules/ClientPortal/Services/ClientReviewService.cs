using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.ClientPortal.DTOs;
using TaskFlow.Api.Modules.Clients.Entities;
using TaskFlow.Api.Modules.Deliverables.Entities;

namespace TaskFlow.Api.Modules.ClientPortal.Services;

public sealed class ClientReviewService(TaskFlowDbContext db, ICurrentUserService currentUser)
    : IClientReviewService
{
    private static readonly HashSet<string> Decisions = new(StringComparer.Ordinal)
        { "approved", "changes-requested", "rejected" };

    public async Task<ClientReviewResponse?> SubmitAsync(
        Guid clientId, Guid projectId, Guid deliverableId, SubmitClientReviewRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUser();
        var decision = request.Decision.Trim();
        var idempotencyKey = request.IdempotencyKey.Trim();
        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        if (!Decisions.Contains(decision))
            throw new ArgumentException("Decision must be approved, changes-requested, or rejected.", nameof(request));
        if (idempotencyKey.Length is < 8 or > 100)
            throw new ArgumentException("Idempotency key must be between 8 and 100 characters.", nameof(request));
        if (comment?.Length > 2000)
            throw new ArgumentException("Review comment cannot exceed 2000 characters.", nameof(request));
        if (decision == "changes-requested" && string.IsNullOrWhiteSpace(comment))
            throw new ArgumentException("A comment is required when requesting changes.", nameof(request));

        var authorized = await (
            from mapping in db.ClientUsers.AsNoTracking()
            join client in db.Clients.AsNoTracking() on mapping.ClientId equals client.Id
            join grant in db.ClientProjectAccesses.AsNoTracking() on client.Id equals grant.ClientId
            join project in db.Projects.AsNoTracking() on grant.ProjectId equals project.Id
            where mapping.ClientId == clientId && mapping.UserId == userId && mapping.IsActive &&
                  client.Status == "active" && grant.ProjectId == projectId && grant.IsActive &&
                  project.Status == "active" && client.WorkspaceId == project.WorkspaceId
            select mapping.Id).AnyAsync(cancellationToken);
        if (!authorized) throw new UnauthorizedAccessException("Active client project access is required.");

        var deliverable = await db.Deliverables.SingleOrDefaultAsync(
            x => x.Id == deliverableId && x.ClientId == clientId && x.ProjectId == projectId &&
                 x.PublishedAtUtc != null &&
                 (x.Status == "published" || x.Status == "approved" ||
                  x.Status == "changes-requested" || x.Status == "rejected"), cancellationToken);
        if (deliverable is null) return null;
        var version = await db.DeliverableVersions.SingleOrDefaultAsync(
            x => x.Id == request.VersionId && x.DeliverableId == deliverableId && x.PublishedAtUtc != null,
            cancellationToken);
        if (version is null) return null;

        var existing = await db.DeliverableReviews.SingleOrDefaultAsync(
            x => x.DeliverableVersionId == version.Id && x.ReviewerUserId == userId &&
                 x.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.Decision != decision || existing.Comment != comment)
                throw new InvalidOperationException("The idempotency key was already used for a different review.");
            return ToResponse(existing);
        }
        if (deliverable.Status != "published")
            throw new InvalidOperationException("This deliverable version has already received a client decision.");

        var now = DateTime.UtcNow;
        var review = new DeliverableReview
        {
            DeliverableVersionId = version.Id, ReviewerUserId = userId,
            Decision = decision, Comment = comment, IdempotencyKey = idempotencyKey, CreatedAtUtc = now
        };
        db.DeliverableReviews.Add(review);
        deliverable.Status = decision;
        deliverable.UpdatedAtUtc = now;
        if (decision == "changes-requested")
        {
            db.ChangeRequests.Add(new ChangeRequest
            {
                DeliverableVersionId = version.Id, CreatedByUserId = userId,
                Description = comment!, Status = "open", CreatedAtUtc = now
            });
        }
        var workspaceId = await db.Clients.Where(x => x.Id == clientId)
            .Select(x => x.WorkspaceId).SingleAsync(cancellationToken);
        db.ClientActivityEvents.Add(new ClientActivityEvent
        {
            WorkspaceId = workspaceId, ClientId = clientId, ProjectId = projectId, ActorUserId = userId,
            Action = decision switch
            {
                "approved" => "DeliverableApproved",
                "changes-requested" => "DeliverableChangesRequested",
                _ => "DeliverableRejected"
            },
            MetadataJson = JsonSerializer.Serialize(new
            {
                deliverableId, projectId, versionId = version.Id, versionNumber = version.VersionNumber
            }),
            OccurredAtUtc = now
        });

        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("The deliverable was reviewed concurrently; reload it before retrying.", ex);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("The review could not be recorded; verify the deliverable state and idempotency key.", ex);
        }
        return ToResponse(review);
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
            throw new UnauthorizedAccessException("An authenticated client user is required.");
        return userId;
    }

    private static ClientReviewResponse ToResponse(DeliverableReview review) =>
        new(review.Id, review.DeliverableVersionId, review.Decision, review.Comment, review.CreatedAtUtc);
}
