using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Workspaces.DTOs;
using TaskFlow.Api.Modules.Workspaces.Services;

namespace TaskFlow.Api.Modules.Workspaces.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces")]
public sealed class WorkspacesController(IWorkspaceService workspaces) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkspaceResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await workspaces.ListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<WorkspaceResponse>> Create(
        CreateWorkspaceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await workspaces.CreateAsync(request.Name, cancellationToken);
            return CreatedAtAction(nameof(List), result);
        }
        catch (UnauthorizedAccessException) { return Unauthorized(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
