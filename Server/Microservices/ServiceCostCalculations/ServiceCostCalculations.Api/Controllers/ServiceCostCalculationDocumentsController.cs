using Microsoft.AspNetCore.Mvc;
using Economist.Http;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.Api.Services;

namespace ServiceCostCalculations.Api.Controllers;

[ApiController]
[Route("api/service-cost-calculation-documents")]
public sealed class ServiceCostCalculationDocumentsController : ControllerBase
{
    private readonly IServiceCostCalculationDocumentService _service;

    public ServiceCostCalculationDocumentsController(
        IServiceCostCalculationDocumentService service)
    {
        _service = service;
    }

    [HttpGet("activity")]
    public async Task<ActionResult<IReadOnlyList<ServiceCostCalculationActivityDto>>> GetActivity(
        [FromQuery] int limit = 12,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _service.GetActivityAsync(limit, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpGet]
    public async Task<ActionResult<ServiceCostCalculationDocumentListItemDto>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            var document = await _service.GetByMonthAsync(year, month, cancellationToken);
            return document is null ? NotFound() : Ok(document);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ServiceCostCalculationDocumentDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _service.GetByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost]
    public async Task<ActionResult<ServiceCostCalculationDocumentDto>> Create(
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(
                model,
                cancellationToken,
                User.GetAuditUserName());
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }

    [HttpPost("{id:long}/processing")]
    public async Task<ActionResult<ServiceCostCalculationProcessingResultDto>> StartProcessing(
        ulong id,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.RequestProcessingAsync(id, cancellationToken);
            return result is null
                ? NotFound()
                : AcceptedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }

    [HttpPost("{id:long}/processing/cancel")]
    public async Task<ActionResult<ServiceCostCalculationProcessingResultDto>> CancelProcessing(
        ulong id,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _service.RequestCancellationAsync(id, cancellationToken);
            return result is null
                ? NotFound()
                : AcceptedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ServiceCostCalculationDocumentDto>> Update(
        ulong id,
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateAsync(
                id,
                model,
                cancellationToken,
                User.GetAuditUserName());
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(ulong id, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.DeleteAsync(id, cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }
}
