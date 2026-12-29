using ActualServiceQuantitiesRegister.Api.Models;
using ActualServiceQuantitiesRegister.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ActualServiceQuantitiesRegister.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly ActualServiceQuantitiesRegisterWorkspaceService _service;

    public UiWorkspacesController(ActualServiceQuantitiesRegisterWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("actual-service-quantities-register")]
    public async Task<ActionResult<ActualServiceQuantitiesRegisterWorkspaceDto>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetByMonthAsync(year, month, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
