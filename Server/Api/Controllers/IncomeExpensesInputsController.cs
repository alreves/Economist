using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess.Entities;
using Api.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/income-expenses-inputs")]
public class IncomeExpensesInputsController : ControllerBase
{
    private readonly IIncomeExpensesInputService _inputService;

    public IncomeExpensesInputsController(IIncomeExpensesInputService inputService)
    {
        _inputService = inputService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesInputDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        [FromQuery] IncomeExpensesTypes? typeId,
        CancellationToken cancellationToken)
    {
        try
        {
            var inputs = await _inputService.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                typeId,
                cancellationToken);
            return Ok(inputs);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<IncomeExpensesInputDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var input = await _inputService.GetByIdAsync(id, cancellationToken);
        return input is null ? NotFound() : Ok(input);
    }

    [HttpPost]
    public async Task<ActionResult<IncomeExpensesInputDto>> Create(
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var created = await _inputService.CreateAsync(
                model,
                cancellationToken,
                User.GetAuditUserName());
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<IncomeExpensesInputDto>> Update(
        ulong id,
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var updated = await _inputService.UpdateAsync(
                id,
                model,
                cancellationToken,
                User.GetAuditUserName());
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(ulong id, CancellationToken cancellationToken)
    {
        var deleted = await _inputService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
