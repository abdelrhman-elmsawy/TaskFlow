using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients/{clientId:guid}/projects")]
public sealed class ClientProjectAccessController(IClientProjectAccessService access) : ControllerBase
{
    [HttpGet("access")]
    public async Task<IActionResult> List(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await access.ListAsync(workspaceId, clientId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("{projectId:guid}/access")]
    public async Task<IActionResult> Grant(Guid workspaceId, Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await access.GrantAsync(workspaceId, clientId, projectId, cancellationToken);
            return result is null ? NotFound() : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpDelete("{projectId:guid}/access")]
    public async Task<IActionResult> Revoke(Guid workspaceId, Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        try { return await access.RevokeAsync(workspaceId, clientId, projectId, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
