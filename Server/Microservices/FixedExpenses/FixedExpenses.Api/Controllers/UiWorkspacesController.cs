using Economist.Documents;
using FixedExpenses.Api.Models;
using FixedExpenses.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FixedExpenses.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly IConditionallyFixedExpenseWorkspaceService _service;

    public UiWorkspacesController(IConditionallyFixedExpenseWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("conditionally-fixed-expenses")]
    public async Task<ActionResult<ConditionallyFixedExpenseWorkspaceDto>> GetByMonth(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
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
                    sortBy,
                    sortDirection,
                    cancellationToken));
            }

            return Ok(await _service.GetByMonthAsync(
                year,
                month,
                sortBy,
                sortDirection,
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("conditionally-fixed-expenses/form")]
    public async Task<ActionResult<ConditionallyFixedExpenseDocumentFormDto>> GetForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? operationDate,
        CancellationToken cancellationToken)
    {
        var form = await _service.GetFormAsync(id, operationDate, cancellationToken);
        return form is null ? NotFound() : Ok(form);
    }
}
