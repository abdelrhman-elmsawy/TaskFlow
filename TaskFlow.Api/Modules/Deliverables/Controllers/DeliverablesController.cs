using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.Deliverables.DTOs;
using TaskFlow.Api.Modules.Deliverables.Services;

namespace TaskFlow.Api.Modules.Deliverables.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}")]
public sealed class DeliverablesController(IDeliverableService deliverables) : ControllerBase
{
    [HttpGet("clients/{clientId:guid}/deliverables")]
    public async Task<IActionResult> List(Guid workspaceId, Guid clientId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await deliverables.ListAsync(workspaceId, clientId, page, pageSize, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("clients/{clientId:guid}/deliverables")]
    public async Task<IActionResult> Create(Guid workspaceId, Guid clientId,
        CreateDeliverableRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await deliverables.CreateAsync(workspaceId, clientId, request, cancellationToken);
            return result is null ? NotFound() : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpGet("deliverables/{deliverableId:guid}")]
    public async Task<IActionResult> Get(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await deliverables.GetAsync(workspaceId, deliverableId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPut("deliverables/{deliverableId:guid}")]
    public async Task<IActionResult> Update(Guid workspaceId, Guid deliverableId,
        UpdateDeliverableRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await deliverables.UpdateAsync(workspaceId, deliverableId, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpPost("deliverables/{deliverableId:guid}/versions")]
    [RequestSizeLimit(55L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 55L * 1024 * 1024)]
    public async Task<IActionResult> UploadVersion(Guid workspaceId, Guid deliverableId,
        IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "A non-empty file is required." });
        if (file.Length > 50L * 1024 * 1024) return StatusCode(StatusCodes.Status413PayloadTooLarge);
        try
        {
            await using var stream = file.OpenReadStream();
            var result = await deliverables.UploadVersionAsync(workspaceId, deliverableId,
                stream, file.FileName, file.ContentType, cancellationToken);
            return result is null ? NotFound() : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidDataException ex) { return StatusCode(StatusCodes.Status413PayloadTooLarge, new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpGet("deliverables/{deliverableId:guid}/versions")]
    public async Task<IActionResult> ListVersions(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await deliverables.ListVersionsAsync(workspaceId, deliverableId, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("deliverables/{deliverableId:guid}/versions/{versionId:guid}/download")]
    public async Task<IActionResult> Download(Guid workspaceId, Guid deliverableId, Guid versionId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await deliverables.DownloadVersionAsync(workspaceId, deliverableId, versionId, cancellationToken);
            return result is null ? NotFound() : File(result.Content, result.ContentType, result.FileName);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("deliverables/{deliverableId:guid}/submit")]
    public async Task<IActionResult> Submit(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try { return await deliverables.SubmitAsync(workspaceId, deliverableId, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpPost("deliverables/{deliverableId:guid}/publish")]
    public async Task<IActionResult> Publish(Guid workspaceId, Guid deliverableId, CancellationToken cancellationToken)
    {
        try { return await deliverables.PublishAsync(workspaceId, deliverableId, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }
}
