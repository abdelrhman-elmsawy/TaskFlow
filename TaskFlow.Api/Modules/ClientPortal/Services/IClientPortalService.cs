using TaskFlow.Api.Modules.ClientPortal.DTOs;

namespace TaskFlow.Api.Modules.ClientPortal.Services;

public interface IClientPortalService
{
    Task<IReadOnlyList<ClientPortalClientResponse>> ListClientsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ClientPortalChangeRequestResponse>?> ListChangeRequestsAsync(Guid clientId, Guid projectId, Guid deliverableId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ClientPortalActivityResponse>?> ListActivityAsync(Guid clientId, int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<ClientPortalProjectResponse>?> ListProjectsAsync(Guid clientId, CancellationToken cancellationToken);
    Task<ClientPortalProjectResponse?> GetProjectAsync(Guid clientId, Guid projectId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ClientPortalDeliverableResponse>?> ListDeliverablesAsync(Guid clientId, Guid projectId, CancellationToken cancellationToken);
    Task<ClientPortalDeliverableResponse?> GetDeliverableAsync(Guid clientId, Guid projectId, Guid deliverableId, CancellationToken cancellationToken);
    Task<ClientPortalDownload?> DownloadVersionAsync(Guid clientId, Guid projectId, Guid deliverableId, Guid versionId, CancellationToken cancellationToken);
}
