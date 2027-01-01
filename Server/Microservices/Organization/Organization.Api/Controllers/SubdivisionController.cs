using Organization.Api.Models;
using Organization.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Organization.Api.Controllers;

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

    [HttpGet("children")]
    public async Task<ActionResult<IReadOnlyList<SubdivisionDto>>> GetChildren(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken)
    {
        var subdivisions = await _subdivisionService.GetChildrenAsync(parentId, cancellationToken);
        return Ok(subdivisions);
    }

    [HttpGet("{id:int}/path")]
    public async Task<ActionResult<IReadOnlyList<SubdivisionDto>>> GetPath(
        int id,
        CancellationToken cancellationToken)
    {
        var path = await _subdivisionService.GetPathAsync(id, cancellationToken);
        return path is null ? NotFound() : Ok(path);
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

        try
        {
            var created = await _subdivisionService.CreateAsync(model, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubdivisionDto>> Update(int id, SaveSubdivisionDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var updated = await _subdivisionService.UpdateAsync(id, model, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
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
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }
}
