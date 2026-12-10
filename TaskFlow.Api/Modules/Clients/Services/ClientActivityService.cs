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
        "ContactCreated", "ContactUpdated", "ContactDeleted"
    };

    public async Task RecordAsync(Guid workspaceId, Guid clientId, string action, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid actorId ||
            currentUser.WorkspaceId != workspaceId)
            throw new UnauthorizedAccessException("An authenticated workspace actor is required.");

        if (!AllowedActions.Contains(action))
            throw new ArgumentException("Unsupported client activity action.", nameof(action));

        var belongsToWorkspace = await db.Clients.AnyAsync(
            x => x.Id == clientId && x.WorkspaceId == workspaceId, cancellationToken);
        if (!belongsToWorkspace)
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
        await db.SaveChangesAsync(cancellationToken);
    }
}
