using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubdivisionController : ControllerBase
{
    private readonly ISubdivisionService _subdivisionService;

    public SubdivisionController(ISubdivisionService subdivisionService)
    {
        _subdivisionService = subdivisionService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubdivisionDto>>> GetAll(CancellationToken cancellationToken)
    {
        var subdivisions = await _subdivisionService.GetAllAsync(cancellationToken);
        return Ok(subdivisions);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubdivisionDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var subdivision = await _subdivisionService.GetByIdAsync(id, cancellationToken);

        return subdivision is null ? NotFound() : Ok(subdivision);
    }

    [HttpPost]
    public async Task<ActionResult<SubdivisionDto>> Create(SaveSubdivisionDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var created = await _subdivisionService.CreateAsync(model, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubdivisionDto>> Update(int id, SaveSubdivisionDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var updated = await _subdivisionService.UpdateAsync(id, model, cancellationToken);

        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _subdivisionService.DeleteAsync(id, cancellationToken);

            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }
}
