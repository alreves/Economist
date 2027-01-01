using Economist.Documents;
using Economist.Http;
using IncomeExpenses.Api.Models;
using IncomeExpenses.Api.Services;
using IncomeExpenses.DataAccess.Entities;
using Microsoft.AspNetCore.Mvc;

namespace IncomeExpenses.Api.Controllers;

[ApiController]
[Route("api/income-expenses-inputs")]
public sealed class IncomeExpensesInputsController : ControllerBase
{
    private readonly IIncomeExpensesInputService _inputService;

    public IncomeExpensesInputsController(IIncomeExpensesInputService inputService)
    {
        _inputService = inputService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesInputListItemDto>>> GetByMonth(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        [FromQuery] IncomeExpensesTypes? typeId,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await _inputService.GetListByMonthAsync(
                year,
                month,
                subdivisionId,
                typeId,
                sortBy,
                sortDirection,
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<IncomeExpensesInputDetailsDto>> GetById(
        ulong id,
        CancellationToken cancellationToken)
    {
        var input = await _inputService.GetDetailsByIdAsync(id, cancellationToken);
        return input is null ? NotFound() : Ok(input);
    }

    [HttpPost]
    public async Task<ActionResult<IncomeExpensesInputDetailsDto>> Create(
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
            var details = await _inputService.GetDetailsByIdAsync(created.Id, cancellationToken)
                ?? throw new InvalidOperationException("Созданный документ не найден.");
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, details);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<IncomeExpensesInputDetailsDto>> Update(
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
            if (updated is null)
            {
                return NotFound();
            }

            var details = await _inputService.GetDetailsByIdAsync(updated.Id, cancellationToken);
            return details is null ? NotFound() : Ok(details);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(ulong id, CancellationToken cancellationToken)
    {
        var deleted = await _inputService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
