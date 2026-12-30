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
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] RegisterListSortField sortBy = RegisterListSortField.Date,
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
            return BadRequest(new { error = ex.Message });
        }
    }
}
