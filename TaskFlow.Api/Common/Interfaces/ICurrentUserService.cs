namespace TaskFlow.Api.Infrastructure.Identity;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    Guid? WorkspaceId { get; }
    bool IsAuthenticated { get; }
}
