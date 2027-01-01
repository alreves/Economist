using Economist.Documents;
using Microsoft.AspNetCore.Mvc;
using Economist.Http;
using ServiceProvision.Api.Models;
using ServiceProvision.Api.Services;

namespace ServiceProvision.Api.Controllers;

[ApiController]
[Route("api/subdivision-service-provision-documents")]
public sealed class SubdivisionServiceProvisionDocumentsController : ControllerBase
{
    private readonly ISubdivisionServiceProvisionDocumentService _service;

    public SubdivisionServiceProvisionDocumentsController(
        ISubdivisionServiceProvisionDocumentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubdivisionServiceProvisionDocumentListItemDto>>> GetByMonth(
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
    public async Task<ActionResult<SubdivisionServiceProvisionDocumentDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _service.GetDetailsByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpGet("recent-subdivisions")]
    public async Task<ActionResult<IReadOnlyList<SubdivisionDto>>> GetRecentSubdivisions(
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
    public async Task<ActionResult<SubdivisionServiceProvisionDocumentDto>> Create(
        SaveSubdivisionServiceProvisionDocumentDto model,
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
    public async Task<ActionResult<SubdivisionServiceProvisionDocumentDto>> Update(
        ulong id,
        SaveSubdivisionServiceProvisionDocumentDto model,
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
