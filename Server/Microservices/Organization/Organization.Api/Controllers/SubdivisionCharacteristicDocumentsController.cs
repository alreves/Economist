using Organization.Api.Models;
using Organization.Api.Services;
using Organization.Api.Extensions;
using Economist.Documents;
using Microsoft.AspNetCore.Mvc;

namespace Organization.Api.Controllers;

[ApiController]
[Route("api/subdivision-characteristic-documents")]
public class SubdivisionCharacteristicDocumentsController : ControllerBase
{
    private readonly ISubdivisionCharacteristicDocumentService _service;

    public SubdivisionCharacteristicDocumentsController(
        ISubdivisionCharacteristicDocumentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubdivisionCharacteristicDocumentListItemDto>>> GetAll(
        [FromQuery] int? subdivisionId,
        [FromQuery] int? characteristicId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documents = await _service.GetListAsync(
                subdivisionId,
                characteristicId,
                fromDate,
                toDate,
                sortBy,
                sortDirection,
                cancellationToken);
            return Ok(documents);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<SubdivisionCharacteristicDocumentDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _service.GetByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost]
    public async Task<ActionResult<SubdivisionCharacteristicDocumentDto>> Create(
        SaveSubdivisionCharacteristicDocumentDto model,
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
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<SubdivisionCharacteristicDocumentDto>> Update(
        ulong id,
        SaveSubdivisionCharacteristicDocumentDto model,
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
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(ulong id, CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

}
