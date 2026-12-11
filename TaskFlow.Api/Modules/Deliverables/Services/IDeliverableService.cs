using TaskFlow.Api.Modules.Deliverables.DTOs;

namespace TaskFlow.Api.Modules.Deliverables.Services;

public interface IDeliverableService
{
    Task<DeliverableListResponse?> ListAsync(Guid workspaceId, Guid clientId, int page, int pageSize, CancellationToken cancellationToken);
    Task<DeliverableResponse?> CreateAsync(Guid workspaceId, Guid clientId, CreateDeliverableRequest request, CancellationToken cancellationToken);
    Task<DeliverableResponse?> GetAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken);
    Task<DeliverableResponse?> UpdateAsync(Guid workspaceId, Guid deliverableId, UpdateDeliverableRequest request, CancellationToken cancellationToken);
    Task<DeliverableVersionResponse?> UploadVersionAsync(Guid workspaceId, Guid deliverableId, Stream content, string fileName, string contentType, CancellationToken cancellationToken);
    Task<IReadOnlyList<DeliverableVersionResponse>?> ListVersionsAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken);
    Task<DeliverableDownload?> DownloadVersionAsync(Guid workspaceId, Guid deliverableId, Guid versionId, CancellationToken cancellationToken);
    Task<bool> SubmitAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken);
    Task<bool> PublishAsync(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken);
}
