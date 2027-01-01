using Microsoft.AspNetCore.Mvc;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.Api.Services;

namespace ServiceCostCalculations.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly IServiceCostCalculationWorkspaceService _service;

    public UiWorkspacesController(IServiceCostCalculationWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("service-cost-calculations")]
    public async Task<ActionResult<ServiceCostCalculationsWorkspaceDto>> GetByMonth(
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

                return Ok(await _service.GetByPeriodAsync(
                    from.Value,
                    to.Value,
                    cancellationToken));
            }

            return Ok(await _service.GetByMonthAsync(year, month, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("service-cost-calculations/form")]
    public async Task<ActionResult<ServiceCostCalculationDocumentFormDto>> GetForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? periodMonth,
        CancellationToken cancellationToken)
    {
        var form = await _service.GetFormAsync(id, periodMonth, cancellationToken);
        return form is null ? NotFound() : Ok(form);
    }
}
