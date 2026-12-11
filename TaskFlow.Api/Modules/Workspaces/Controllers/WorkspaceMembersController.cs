using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Workspaces.DTOs;
using TaskFlow.Api.Modules.Workspaces.Services;

namespace TaskFlow.Api.Modules.Workspaces.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/members")]
public sealed class WorkspaceMembersController(IWorkspaceMemberService members) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await members.ListAsync(workspaceId, cancellationToken);
        return result is null ? Forbid() : Ok(result);
    }

    [HttpPut("{userId:guid}/role")]
    public async Task<IActionResult> UpdateRole(Guid workspaceId, Guid userId,
        UpdateWorkspaceMemberRoleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await members.UpdateRoleAsync(workspaceId, userId, request.Role, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Remove(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            return await members.RemoveAsync(workspaceId, userId, cancellationToken) ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }
}
