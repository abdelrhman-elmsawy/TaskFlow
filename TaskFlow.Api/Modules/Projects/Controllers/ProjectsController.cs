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
            return result is null ? Forbid() : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPut("{projectId:guid}")]
    public async Task<IActionResult> Update(Guid workspaceId, Guid projectId,
        UpdateProjectRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await projects.UpdateAsync(workspaceId, projectId, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("{projectId:guid}/archive")]
    public async Task<IActionResult> Archive(Guid workspaceId, Guid projectId, CancellationToken cancellationToken)
    {
        try { return await projects.SetArchivedAsync(workspaceId, projectId, true, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("{projectId:guid}/restore")]
    public async Task<IActionResult> Restore(Guid workspaceId, Guid projectId, CancellationToken cancellationToken)
    {
        try { return await projects.SetArchivedAsync(workspaceId, projectId, false, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
