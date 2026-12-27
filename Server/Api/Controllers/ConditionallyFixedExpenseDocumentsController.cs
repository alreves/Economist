using Api.Extensions;
using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/conditionally-fixed-expense-documents")]
public class ConditionallyFixedExpenseDocumentsController : ControllerBase
{
    private readonly IConditionallyFixedExpenseDocumentService _service;

    public ConditionallyFixedExpenseDocumentsController(
        IConditionallyFixedExpenseDocumentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConditionallyFixedExpenseDocumentDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            var documents = await _service.GetByMonthAsync(year, month, cancellationToken);
            return Ok(documents);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _service.GetByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDto>> Create(
        SaveConditionallyFixedExpenseDocumentDto model,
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
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDto>> Update(
        ulong id,
        SaveConditionallyFixedExpenseDocumentDto model,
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
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(ulong id, CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
