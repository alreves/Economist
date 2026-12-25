using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/income-expenses-items")]
public class IncomeExpensesItemsController : ControllerBase
{
    private readonly IIncomeExpensesItemService _itemService;

    public IncomeExpensesItemsController(IIncomeExpensesItemService itemService)
    {
        _itemService = itemService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesItemDto>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _itemService.GetAllAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("children")]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesItemDto>>> GetChildren(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken)
    {
        var items = await _itemService.GetChildrenAsync(parentId, cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}/path")]
    public async Task<ActionResult<IReadOnlyList<IncomeExpensesItemDto>>> GetPath(
        int id,
        CancellationToken cancellationToken)
    {
        var path = await _itemService.GetPathAsync(id, cancellationToken);

        return path is null ? NotFound() : Ok(path);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncomeExpensesItemDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _itemService.GetByIdAsync(id, cancellationToken);

        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<IncomeExpensesItemDto>> Create(SaveIncomeExpensesItemDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var created = await _itemService.CreateAsync(model, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IncomeExpensesItemDto>> Update(int id, SaveIncomeExpensesItemDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var updated = await _itemService.UpdateAsync(id, model, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _itemService.DeleteAsync(id, cancellationToken);

            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }
}
