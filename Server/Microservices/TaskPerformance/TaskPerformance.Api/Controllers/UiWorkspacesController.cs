using Microsoft.AspNetCore.Mvc;
using TaskPerformance.Api.Models;
using TaskPerformance.Api.Services;

namespace TaskPerformance.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly ISubdivisionTaskPerformanceWorkspaceService _service;

    public UiWorkspacesController(ISubdivisionTaskPerformanceWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("subdivision-task-performance")]
    public async Task<ActionResult<SubdivisionTaskPerformanceWorkspaceDto>> GetByMonth(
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

    [HttpGet("subdivision-task-performance/form")]
    public async Task<ActionResult<SubdivisionTaskPerformanceDocumentFormDto>> GetForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? periodMonth,
        CancellationToken cancellationToken)
    {
        var form = await _service.GetFormAsync(id, periodMonth, cancellationToken);
        return form is null ? NotFound() : Ok(form);
    }
}
