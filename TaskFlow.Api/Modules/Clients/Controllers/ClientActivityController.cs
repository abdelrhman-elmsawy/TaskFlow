using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Infrastructure.Identity;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients/{clientId:guid}/activity")]
public sealed class ClientActivityController(TaskFlowDbContext db, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, Guid clientId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId) return Unauthorized();
        if (currentUser.WorkspaceId != workspaceId) return Forbid();
        var isMember = await (
            from member in db.WorkspaceMembers.AsNoTracking()
            join workspace in db.Workspaces.AsNoTracking() on member.WorkspaceId equals workspace.Id
            where member.WorkspaceId == workspaceId && member.UserId == userId && !workspace.IsArchived
            select member.Id).AnyAsync(ct);
        if (!isMember) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize)
            return BadRequest(new { error = "Page must be positive, safely pageable, and pageSize must be between 1 and 100." });

        var clientExists = await db.Clients.AsNoTracking()
            .AnyAsync(x => x.Id == clientId && x.WorkspaceId == workspaceId, ct);
        if (!clientExists) return NotFound();

        var query = db.ClientActivityEvents.AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId && x.ClientId == clientId);
        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.OccurredAtUtc).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ClientActivityResponse(x.Id, x.ClientId, x.ActorUserId, x.Action, x.OccurredAtUtc))
            .ToListAsync(ct);
        return Ok(new { items, page, pageSize, totalCount });
    }
}

public sealed record ClientActivityResponse(
    Guid Id, Guid ClientId, Guid ActorUserId, string Action, DateTime OccurredAtUtc);
