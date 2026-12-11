using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Projects.DTOs;
using TaskFlow.Api.Modules.Projects.Services;

namespace TaskFlow.Api.Modules.Projects.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/projects/{projectId:guid}/members")]
public sealed class ProjectMembersController(IProjectMemberService members) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await members.ListAsync(workspaceId, projectId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost]
    public async Task<IActionResult> Add(Guid workspaceId, Guid projectId,
        AddProjectMemberRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var added = await members.AddAsync(workspaceId, projectId, request.UserId, request.Role, cancellationToken);
            return added ? StatusCode(StatusCodes.Status201Created) : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Remove(Guid workspaceId, Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            return await members.RemoveAsync(workspaceId, projectId, userId, cancellationToken)
                ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
