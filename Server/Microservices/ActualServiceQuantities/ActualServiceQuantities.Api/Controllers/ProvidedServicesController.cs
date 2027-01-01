using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ActualServiceQuantities.Api.Controllers;

[ApiController]
[Route("api/provided-services")]
public sealed class ProvidedServicesController : ControllerBase
{
    private readonly IProvidedServiceService _service;

    public ProvidedServicesController(IProvidedServiceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProvidedServiceDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(cancellationToken));

    [HttpGet("children")]
    public async Task<ActionResult<IReadOnlyList<ProvidedServiceDto>>> GetChildren(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetChildrenAsync(parentId, cancellationToken));

    [HttpGet("{id:int}/path")]
    public async Task<ActionResult<IReadOnlyList<ProvidedServiceDto>>> GetPath(
        int id,
        CancellationToken cancellationToken)
    {
        var path = await _service.GetPathAsync(id, cancellationToken);
        return path is null ? NotFound() : Ok(path);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProvidedServiceDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<ProvidedServiceDto>> Create(
        SaveProvidedServiceDto model,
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
    public async Task<ActionResult<ProvidedServiceDto>> Update(
        int id,
        SaveProvidedServiceDto model,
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
