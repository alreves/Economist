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
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? subdivisionId,
        [FromQuery] IncomeExpensesTypes? typeId,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null,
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
                    subdivisionId,
                    sortBy,
                    sortDirection,
                    cancellationToken,
                    page,
                    pageSize,
                    typeId));
            }

            return Ok(await _service.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                sortBy,
                sortDirection,
                cancellationToken,
                page,
                pageSize,
                typeId));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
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
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}
