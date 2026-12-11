using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Modules.ClientPortal.DTOs;
using TaskFlow.Api.Modules.ClientPortal.Services;

namespace TaskFlow.Api.Modules.ClientPortal.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/client-portal/clients/{clientId:guid}/projects/{projectId:guid}/deliverables/{deliverableId:guid}/reviews")]
public sealed class ClientReviewsController(IClientReviewService reviews) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Submit(Guid clientId, Guid projectId, Guid deliverableId,
        SubmitClientReviewRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await reviews.SubmitAsync(clientId, projectId, deliverableId, request, cancellationToken);
            return result is null ? NotFound() : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }
}
