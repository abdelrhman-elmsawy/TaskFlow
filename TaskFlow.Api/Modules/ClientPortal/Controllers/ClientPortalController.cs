using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.ClientPortal.Services;

namespace TaskFlow.Api.Modules.ClientPortal.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/client-portal/clients/{clientId:guid}")]
public sealed class ClientPortalController(IClientPortalService portal) : ControllerBase
{
    [HttpGet("activity")]
    public async Task<IActionResult> Activity(Guid clientId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await portal.ListActivityAsync(clientId, page, pageSize, cancellationToken);
            return result is null ? Forbid() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpGet("projects")]
    public async Task<IActionResult> Projects(Guid clientId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await portal.ListProjectsAsync(clientId, cancellationToken);
            return result is null ? Forbid() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("projects/{projectId:guid}")]
    public async Task<IActionResult> Project(Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await portal.GetProjectAsync(clientId, projectId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("projects/{projectId:guid}/deliverables")]
    public async Task<IActionResult> Deliverables(Guid clientId, Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await portal.ListDeliverablesAsync(clientId, projectId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("projects/{projectId:guid}/deliverables/{deliverableId:guid}/change-requests")]
    public async Task<IActionResult> ChangeRequests(Guid clientId, Guid projectId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await portal.ListChangeRequestsAsync(clientId, projectId, deliverableId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("projects/{projectId:guid}/deliverables/{deliverableId:guid}")]
    public async Task<IActionResult> Deliverable(Guid clientId, Guid projectId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await portal.GetDeliverableAsync(clientId, projectId, deliverableId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("projects/{projectId:guid}/deliverables/{deliverableId:guid}/versions/{versionId:guid}/download")]
    public async Task<IActionResult> Download(Guid clientId, Guid projectId, Guid deliverableId, Guid versionId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await portal.DownloadVersionAsync(clientId, projectId, deliverableId, versionId, cancellationToken);
            if (result is null) return NotFound();
            Response.Headers["Cache-Control"] = "private, no-store";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(result.Content, result.ContentType, result.FileName);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
