using FinancialReports.Api.Models;
using FinancialReports.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinancialReports.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class FinancialReportsController : ControllerBase
{
    private readonly FinancialReportService _service;

    public FinancialReportsController(FinancialReportService service)
    {
        _service = service;
    }

    [HttpGet("financial-reports")]
    public async Task<ActionResult<FinancialReportsWorkspaceDto>> Get(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetAsync(year, month, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
