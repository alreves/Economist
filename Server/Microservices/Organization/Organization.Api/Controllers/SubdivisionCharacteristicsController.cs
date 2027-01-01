using Organization.Api.Models;
using Organization.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Organization.Api.Controllers;

[ApiController]
[Route("api/subdivision-characteristics")]
public class SubdivisionCharacteristicsController : ControllerBase
{
    private readonly ISubdivisionCharacteristicService _service;

    public SubdivisionCharacteristicsController(ISubdivisionCharacteristicService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubdivisionCharacteristicDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var characteristics = await _service.GetAllAsync(cancellationToken);
        return Ok(characteristics);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubdivisionCharacteristicDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var characteristic = await _service.GetByIdAsync(id, cancellationToken);
        return characteristic is null ? NotFound() : Ok(characteristic);
    }

    [HttpPost]
    public async Task<ActionResult<SubdivisionCharacteristicDto>> Create(
        SaveSubdivisionCharacteristicDto model,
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
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubdivisionCharacteristicDto>> Update(
        int id,
        SaveSubdivisionCharacteristicDto model,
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
            var deleted = await _service.DeleteAsync(id, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфликт состояния", detail: ex.Message);
        }
    }
}
