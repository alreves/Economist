using Api.Extensions;
using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/subdivision-task-performance-documents")]
public class SubdivisionTaskPerformanceDocumentsController : ControllerBase
{
    private readonly ISubdivisionTaskPerformanceDocumentService _service;

    public SubdivisionTaskPerformanceDocumentsController(
        ISubdivisionTaskPerformanceDocumentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubdivisionTaskPerformanceDocumentListItemDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            var documents = await _service.GetListByMonthAsync(year, month, cancellationToken);
            return Ok(documents);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<SubdivisionTaskPerformanceDocumentDto>> GetById(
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
            var subdivisions = await _service.GetRecentSubdivisionsAsync(
                limit,
                cancellationToken);
            return Ok(subdivisions);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost]
    public async Task<ActionResult<SubdivisionTaskPerformanceDocumentDto>> Create(
        SaveSubdivisionTaskPerformanceDocumentDto model,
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
    public async Task<ActionResult<SubdivisionTaskPerformanceDocumentDto>> Update(
        ulong id,
        SaveSubdivisionTaskPerformanceDocumentDto model,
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
