using Organization.Api.Models;
using Organization.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Organization.Api.Controllers;

[ApiController]
[Route("api/subdivision-characteristic-register")]
public class SubdivisionCharacteristicRegisterController : ControllerBase
{
    private readonly ISubdivisionCharacteristicRegisterService _service;

    public SubdivisionCharacteristicRegisterController(
        ISubdivisionCharacteristicRegisterService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubdivisionCharacteristicRegisterEntryDto>>> Get(
        [FromQuery] DateOnly? asOfDate,
        [FromQuery] int? subdivisionId,
        [FromQuery] int? characteristicId,
        CancellationToken cancellationToken)
    {
        var entries = await _service.GetAsync(
            asOfDate,
            subdivisionId,
            characteristicId,
            cancellationToken);
        return Ok(entries);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubdivisionCharacteristicRegisterEntryDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var entry = await _service.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : Ok(entry);
    }
}
