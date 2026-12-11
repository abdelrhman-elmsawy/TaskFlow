using TaskFlow.Api.Modules.Deliverables.DTOs;

namespace TaskFlow.Api.Modules.Deliverables.Services;

public interface IChangeRequestService
{
    Task<IReadOnlyList<ChangeRequestResponse>?> ListAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken);
    Task<bool> UpdateStatusAsync(Guid workspaceId, Guid deliverableId, Guid changeRequestId,
        string status, CancellationToken cancellationToken);
}
