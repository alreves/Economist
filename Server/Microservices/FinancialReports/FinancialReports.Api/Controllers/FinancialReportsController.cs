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
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        try
        {
            if (from.HasValue || to.HasValue)
            {
                if (!from.HasValue || !to.HasValue || from > to)
                {
                    throw new ArgumentException("Укажите корректный период: дата начала не позже даты окончания.");
                }

                return Ok(await _service.GetPeriodAsync(
                    from.Value,
                    to.Value,
                    cancellationToken));
            }

            if (!year.HasValue || !month.HasValue)
            {
                return Ok(await _service.GetLatestAsync(cancellationToken));
            }

            return Ok(await _service.GetAsync(year.Value, month.Value, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}
