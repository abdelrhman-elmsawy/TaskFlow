using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Common.Email;
using TaskFlow.Api.Modules.Clients.DTOs;
using TaskFlow.Api.Modules.Clients.Services;

namespace TaskFlow.Api.Modules.Clients.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/clients/{clientId:guid}/invitations")]
public sealed class ClientInvitationsController(IClientInvitationService invitations) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(Guid workspaceId, Guid clientId,
        CreateClientInvitationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await invitations.CreateAsync(workspaceId, clientId, request.Email, cancellationToken);
            return result is null ? NotFound() : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
        catch (EmailDeliveryException ex) { return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message }); }
    }

    [HttpDelete("{invitationId:guid}")]
    public async Task<IActionResult> Revoke(Guid workspaceId, Guid clientId, Guid invitationId, CancellationToken cancellationToken)
    {
        try
        {
            return await invitations.RevokeAsync(workspaceId, clientId, invitationId, cancellationToken)
                ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }
}

[ApiController]
[Route("api/v1/client-invitations")]
public sealed class ClientInvitationAcceptanceController(IClientInvitationService invitations) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{token}")]
    public async Task<IActionResult> Get(string token, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
        var result = await invitations.GetPendingAsync(token, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [Authorize]
    [HttpPost("accept")]
    public async Task<IActionResult> Accept(AcceptClientInvitationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await invitations.AcceptAsync(request.Token, cancellationToken) ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }

    [Authorize]
    [HttpPost("decline")]
    public async Task<IActionResult> Decline(AcceptClientInvitationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await invitations.DeclineAsync(request.Token, cancellationToken) ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
