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
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        [FromQuery] RegisterListSortField sortBy = RegisterListSortField.Date,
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
}
