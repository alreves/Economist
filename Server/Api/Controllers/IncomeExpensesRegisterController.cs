using Economist.Data.Models;
using Economist.Data.Register;
using Economist.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/income-expenses-register")]
public class IncomeExpensesRegisterController : ControllerBase
{
    private readonly IIncomeExpensesRegisterClient _registerClient;

    public IncomeExpensesRegisterController(
        IIncomeExpensesRegisterClient registerClient)
    {
        _registerClient = registerClient;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesRegisterEntryDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var entries = await _registerClient.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                cancellationToken);
            return Ok(entries);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncomeExpensesRegisterEntryDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var entry = await _registerClient.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : Ok(entry);
    }
}
