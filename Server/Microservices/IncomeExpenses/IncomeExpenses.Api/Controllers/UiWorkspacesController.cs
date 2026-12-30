using Economist.Documents;
using IncomeExpenses.Api.Models;
using IncomeExpenses.Api.Services;
using IncomeExpenses.DataAccess.Entities;
using Microsoft.AspNetCore.Mvc;

namespace IncomeExpenses.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly IIncomeExpensesWorkspaceService _service;

    public UiWorkspacesController(IIncomeExpensesWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("income-expenses")]
    public async Task<ActionResult<IncomeExpensesWorkspaceDto>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _service.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                sortBy,
                sortDirection,
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("income-expenses/form")]
    public async Task<ActionResult<IncomeExpensesInputFormDto>> GetForm(
        [FromQuery] ulong? id,
        [FromQuery] IncomeExpensesTypes? typeId,
        [FromQuery] DateOnly? operationDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var form = await _service.GetFormAsync(
                id,
                typeId,
                operationDate,
                cancellationToken);
            return form is null ? NotFound() : Ok(form);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
