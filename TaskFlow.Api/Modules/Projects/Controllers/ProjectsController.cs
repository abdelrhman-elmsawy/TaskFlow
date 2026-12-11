using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Projects.DTOs;
using TaskFlow.Api.Modules.Projects.Services;

namespace TaskFlow.Api.Modules.Projects.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/projects")]
public sealed class ProjectsController(IProjectService projects) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, CancellationToken cancellationToken)
    {
        var result = await projects.ListAsync(workspaceId, cancellationToken);
        return result is null ? Forbid() : Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid workspaceId, CreateProjectRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await projects.CreateAsync(workspaceId, request, cancellationToken);
            return result is null ? Forbid() : CreatedAtAction(nameof(List), new { workspaceId }, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
