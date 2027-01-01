using Economist.Http;
using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.Api.Services;
using Economist.Documents;
using Microsoft.AspNetCore.Mvc;

namespace ActualServiceQuantities.Api.Controllers;

[ApiController]
[Route("api/actual-service-quantity-documents")]
public sealed class ActualServiceQuantityDocumentsController : ControllerBase
{
    private readonly IActualServiceQuantityDocumentService _service;

    public ActualServiceQuantityDocumentsController(
        IActualServiceQuantityDocumentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ActualServiceQuantityDocumentListItemDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _service.GetListByMonthAsync(
                year,
                month,
                sortBy,
                sortDirection,
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ActualServiceQuantityDocumentDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _service.GetByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpGet("recent-subdivisions")]
    public async Task<ActionResult<IReadOnlyList<SubdivisionOptionDto>>> GetRecentSubdivisions(
        [FromQuery] int limit = 5,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _service.GetRecentSubdivisionsAsync(limit, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpPost]
    public async Task<ActionResult<ActualServiceQuantityDocumentDto>> Create(
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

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

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ActualServiceQuantityDocumentDto>> Update(
        ulong id,
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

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
        var deleted = await _service.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
