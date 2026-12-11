using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.ClientPortal.Services;

namespace TaskFlow.Api.Modules.ClientPortal.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/client-portal/clients")]
public sealed class ClientPortalClientsController(IClientPortalService portal) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        try { return Ok(await portal.ListClientsAsync(cancellationToken)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
