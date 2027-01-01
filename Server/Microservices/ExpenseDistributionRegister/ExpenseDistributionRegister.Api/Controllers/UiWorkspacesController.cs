using ExpenseDistributionRegister.Api.Models;
using ExpenseDistributionRegister.Api.Services;
using Economist.Documents;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseDistributionRegister.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly ExpenseDistributionRegisterWorkspaceService _service;

    public UiWorkspacesController(ExpenseDistributionRegisterWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet("expense-distribution-register")]
    public async Task<ActionResult<ExpenseDistributionRegisterWorkspaceDto>> GetByMonth(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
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
                    sortBy,
                    sortDirection,
                    cancellationToken,
                    page,
                    pageSize));
            }

            return Ok(await _service.GetByMonthAsync(
                year,
                month,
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
