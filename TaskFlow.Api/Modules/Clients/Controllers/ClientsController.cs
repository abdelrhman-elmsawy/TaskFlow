using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients")]
public sealed class ClientsController(IClientService clients, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ClientListResponse>> List(Guid workspaceId, [FromQuery] string? search,
        [FromQuery] string? status = "all", [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!CanAccessWorkspace(workspaceId)) return Forbid();
        if (status is not ("all" or "active" or "invited" or "archived"))
            return BadRequest(new { error = "Invalid client status." });
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize)
            return BadRequest(new { error = "Page must be positive, safely pageable, and pageSize must be between 1 and 100." });
        if (search?.Length > 120)
            return BadRequest(new { error = "Search cannot exceed 120 characters." });
        return Ok(await clients.ListAsync(workspaceId, search, status, page, pageSize, cancellationToken));
    }

    [HttpGet("{clientId:guid}")]
    public async Task<ActionResult<ClientResponse>> Get(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        if (!CanAccessWorkspace(workspaceId)) return Forbid();
        var result = await clients.GetAsync(workspaceId, clientId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ClientResponse>> Create(Guid workspaceId, CreateClientRequest request, CancellationToken cancellationToken)
    {
        if (!CanAccessWorkspace(workspaceId)) return Forbid();
        try
        {
            var result = await clients.CreateAsync(workspaceId, request, cancellationToken);
            return CreatedAtAction(nameof(Get), new { workspaceId, clientId = result.Id }, result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPut("{clientId:guid}")]
    public async Task<ActionResult<ClientResponse>> Update(Guid workspaceId, Guid clientId, UpdateClientRequest request, CancellationToken cancellationToken)
    {
        if (!CanAccessWorkspace(workspaceId)) return Forbid();
        try
        {
            var result = await clients.UpdateAsync(workspaceId, clientId, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("{clientId:guid}/archive")]
    public async Task<IActionResult> Archive(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        if (!CanAccessWorkspace(workspaceId)) return Forbid();
        try { return await clients.SetArchivedAsync(workspaceId, clientId, true, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost("{clientId:guid}/restore")]
    public async Task<IActionResult> Restore(Guid workspaceId, Guid clientId, CancellationToken cancellationToken)
    {
        if (!CanAccessWorkspace(workspaceId)) return Forbid();
        try { return await clients.SetArchivedAsync(workspaceId, clientId, false, cancellationToken) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private bool CanAccessWorkspace(Guid workspaceId) =>
        currentUser.IsAuthenticated && currentUser.UserId.HasValue && currentUser.WorkspaceId == workspaceId;
}
