using Api.Extensions;
using Economist.Data.FixedExpenses;
using Economist.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/conditionally-fixed-expense-documents")]
public class ConditionallyFixedExpenseDocumentsController : ControllerBase
{
    private readonly IConditionallyFixedExpenseDocumentClient _client;

    public ConditionallyFixedExpenseDocumentsController(
        IConditionallyFixedExpenseDocumentClient client)
    {
        _client = client;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        try
        {
            var documents = await _client.GetByMonthAsync(year, month, cancellationToken);
            return Ok(documents);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDetailsDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _client.GetByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDetailsDto>> Create(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var created = await _client.CreateAsync(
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
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDetailsDto>> Update(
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
            var updated = await _client.UpdateAsync(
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
        var deleted = await _client.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
