using ExpenseDistributionRegister.Api.Models;
using ExpenseDistributionRegister.Api.Services;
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
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetByMonthAsync(year, month, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
