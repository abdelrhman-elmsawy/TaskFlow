using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Deliverables.DTOs;
using TaskFlow.Api.Modules.Deliverables.Services;

namespace TaskFlow.Api.Modules.Deliverables.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/deliverables/{deliverableId:guid}/change-requests")]
public sealed class ChangeRequestsController(IChangeRequestService requests) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await requests.ListAsync(workspaceId, deliverableId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPatch("{changeRequestId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid workspaceId, Guid deliverableId,
        Guid changeRequestId, UpdateChangeRequestStatusRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await requests.UpdateStatusAsync(workspaceId, deliverableId, changeRequestId,
                request.Status, cancellationToken) ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }
}
