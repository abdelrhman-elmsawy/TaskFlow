using TaskFlow.Api.Modules.ClientPortal.DTOs;

namespace TaskFlow.Api.Modules.ClientPortal.Services;

public interface IClientReviewService
{
    Task<ClientReviewResponse?> SubmitAsync(Guid clientId, Guid projectId, Guid deliverableId,
        SubmitClientReviewRequest request, CancellationToken cancellationToken);
}
