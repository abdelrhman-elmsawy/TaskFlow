using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients/{clientId:guid}/contacts")]
public sealed class ClientContactsController(
    IClientContactService contacts,
    IClientActivityService activity,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, Guid clientId, CancellationToken ct)
    {
        if (!CanAccess(workspaceId)) return Forbid();
        var result = await contacts.ListAsync(workspaceId, clientId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid workspaceId, Guid clientId, CreateClientContactRequest request, CancellationToken ct)
    {
        if (!CanAccess(workspaceId)) return Forbid();
        try
        {
            var result = await contacts.CreateAsync(workspaceId, clientId, request, ct);
            if (result is null) return NotFound();
            await activity.RecordAsync(workspaceId, clientId, "ContactCreated", ct);
            return CreatedAtAction(nameof(List), new { workspaceId, clientId }, result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpPut("{contactId:guid}")]
    public async Task<IActionResult> Update(Guid workspaceId, Guid clientId, Guid contactId, UpdateClientContactRequest request, CancellationToken ct)
    {
        if (!CanAccess(workspaceId)) return Forbid();
        try
        {
            var result = await contacts.UpdateAsync(workspaceId, clientId, contactId, request, ct);
            if (result is null) return NotFound();
            await activity.RecordAsync(workspaceId, clientId, "ContactUpdated", ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [HttpDelete("{contactId:guid}")]
    public async Task<IActionResult> Delete(Guid workspaceId, Guid clientId, Guid contactId, CancellationToken ct)
    {
        if (!CanAccess(workspaceId)) return Forbid();
        if (!await contacts.DeleteAsync(workspaceId, clientId, contactId, ct)) return NotFound();
        await activity.RecordAsync(workspaceId, clientId, "ContactDeleted", ct);
        return NoContent();
    }

    private bool CanAccess(Guid workspaceId) =>
        currentUser.IsAuthenticated && currentUser.UserId.HasValue && currentUser.WorkspaceId == workspaceId;
}
