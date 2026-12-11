using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients/{clientId:guid}/contacts")]
public sealed class ClientContactsController(
    IClientContactService contacts, ICurrentUserService currentUser, TaskFlowDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, Guid clientId, CancellationToken ct)
    {
        if (!await CanAccessAsync(workspaceId, ct)) return Forbid();
        try
        {
            var result = await contacts.ListAsync(workspaceId, clientId, ct);
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid workspaceId, Guid clientId, CreateClientContactRequest request, CancellationToken ct)
    {
        if (!await CanAccessAsync(workspaceId, ct)) return Forbid();
        try
        {
            var result = await contacts.CreateAsync(workspaceId, clientId, request, ct);
            return result is null ? NotFound() : CreatedAtAction(nameof(List), new { workspaceId, clientId }, result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPut("{contactId:guid}")]
    public async Task<IActionResult> Update(Guid workspaceId, Guid clientId, Guid contactId, UpdateClientContactRequest request, CancellationToken ct)
    {
        if (!await CanAccessAsync(workspaceId, ct)) return Forbid();
        try
        {
            var result = await contacts.UpdateAsync(workspaceId, clientId, contactId, request, ct);
            return result is null ? NotFound() : Ok(result);
        }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{contactId:guid}")]
    public async Task<IActionResult> Delete(Guid workspaceId, Guid clientId, Guid contactId, CancellationToken ct)
    {
        if (!await CanAccessAsync(workspaceId, ct)) return Forbid();
        try { return await contacts.DeleteAsync(workspaceId, clientId, contactId, ct) ? NoContent() : NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private async Task<bool> CanAccessAsync(Guid workspaceId, CancellationToken ct)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId ||
            currentUser.WorkspaceId != workspaceId) return false;
        return await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Id).AnyAsync(ct);
    }
}
