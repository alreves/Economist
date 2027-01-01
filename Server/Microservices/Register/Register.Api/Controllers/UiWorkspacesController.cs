using Economist.Documents;
using Microsoft.AspNetCore.Mvc;
using Register.Api.Models;
using Register.Api.Services;

namespace Register.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly RegisterWorkspaceService _service;

    public UiWorkspacesController(RegisterWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("income-expenses-register")]
    public async Task<ActionResult<RegisterWorkspaceDto>> GetIncomeExpensesRegister(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? subdivisionId,
        [FromQuery] RegisterListSortField sortBy = RegisterListSortField.Date,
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
                    pageSize));
            }

            return Ok(await _service.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                sortBy,
                sortDirection,
                cancellationToken,
                page,
                pageSize));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}
