using Economist.Documents;
using Economist.Http;
using FixedExpenses.Api.Models;
using FixedExpenses.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FixedExpenses.Api.Controllers;

[ApiController]
[Route("api/conditionally-fixed-expense-documents")]
public sealed class ConditionallyFixedExpenseDocumentsController : ControllerBase
{
    private readonly IConditionallyFixedExpenseDocumentService _service;

    public ConditionallyFixedExpenseDocumentsController(
        IConditionallyFixedExpenseDocumentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _service.GetByMonthAsync(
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
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDetailsDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var document = await _service.GetByIdAsync(id, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDetailsDto>> Create(
        SaveConditionallyFixedExpenseDocumentRequest model,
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
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentDetailsDto>> Update(
        ulong id,
        SaveConditionallyFixedExpenseDocumentRequest model,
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
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(ulong id, CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
