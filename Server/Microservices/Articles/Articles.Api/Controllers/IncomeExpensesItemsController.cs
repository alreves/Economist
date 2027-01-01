using Articles.Api.Models;
using Articles.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Articles.Api.Controllers;

[ApiController]
[Route("api/income-expenses-items")]
public sealed class IncomeExpensesItemsController : ControllerBase
{
    private readonly IIncomeExpensesItemService _service;

    public IncomeExpensesItemsController(IIncomeExpensesItemService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesItemDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(cancellationToken));

    [HttpGet("children")]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesItemDto>>> GetChildren(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetChildrenAsync(parentId, cancellationToken));

    [HttpGet("{id:int}/path")]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesItemDto>>> GetPath(
        int id,
        CancellationToken cancellationToken)
    {
        var path = await _service.GetPathAsync(id, cancellationToken);
        return path is null ? NotFound() : Ok(path);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncomeExpensesItemDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<IncomeExpensesItemDto>> Create(
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var created = await _service.CreateAsync(model, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IncomeExpensesItemDto>> Update(
        int id,
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var updated = await _service.UpdateAsync(id, model, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await _service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
