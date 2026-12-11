using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients/{clientId:guid}/users")]
public sealed class ClientUsersController(IClientUserService users) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await users.ListAsync(workspaceId, clientId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Revoke(Guid workspaceId, Guid clientId, Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            return await users.RevokeAsync(workspaceId, clientId, userId, cancellationToken)
                ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
