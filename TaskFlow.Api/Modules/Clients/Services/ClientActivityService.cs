using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.Entities;

namespace TaskFlow.Api.Modules.Clients.Services;

public sealed class ClientActivityService(TaskFlowDbContext db, ICurrentUserService currentUser)
    : IClientActivityService
{
    private static readonly HashSet<string> AllowedActions = new(StringComparer.Ordinal)
    {
        "ClientCreated", "ClientUpdated", "ClientArchived", "ClientRestored",
        "ContactCreated", "ContactUpdated", "ContactDeleted",
        "DeliverableApproved", "DeliverableChangesRequested", "DeliverableRejected", "DeliverablePublished"
    };

    public async Task AddAsync(Guid workspaceId, Guid clientId, string action, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid actorId ||
            currentUser.WorkspaceId != workspaceId)
            throw new UnauthorizedAccessException("An authenticated workspace actor is required.");

        if (!AllowedActions.Contains(action))
            throw new ArgumentException("Unsupported client activity action.", nameof(action));

        var clientIsTracked = db.Clients.Local.Any(x => x.Id == clientId && x.WorkspaceId == workspaceId);
        var clientExists = clientIsTracked || await db.Clients.AnyAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId, cancellationToken);
        if (!clientExists)
            throw new InvalidOperationException("Client was not found in the authorized workspace.");

        db.Set<ClientActivityEvent>().Add(new ClientActivityEvent
        {
            WorkspaceId = workspaceId,
            ClientId = clientId,
            ActorUserId = actorId,
            Action = action,
            MetadataJson = JsonSerializer.Serialize(new { source = "client-module" }),
            OccurredAtUtc = DateTime.UtcNow
        });
        // Intentionally do not call SaveChanges here. The owning mutation service
        // persists the business change and audit event together in one SaveChanges.
    }
}
