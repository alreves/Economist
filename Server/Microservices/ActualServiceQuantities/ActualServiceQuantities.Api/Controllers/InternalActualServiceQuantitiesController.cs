using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ActualServiceQuantities.Api.Controllers;

[ApiController]
[Route("api/internal/actual-service-quantities")]
public sealed class InternalActualServiceQuantitiesController : ControllerBase
{
    private readonly IActualServiceQuantityDocumentService _service;

    public InternalActualServiceQuantitiesController(
        IActualServiceQuantityDocumentService service)
    {
        _service = service;
    }

    [HttpGet("month-totals")]
    public async Task<ActionResult<IReadOnlyList<ActualServiceQuantityMonthTotalDto>>> GetMonthTotals(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetMonthTotalsAsync(year, month, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}
