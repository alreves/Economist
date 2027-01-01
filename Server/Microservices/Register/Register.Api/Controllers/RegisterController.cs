using Economist.Documents;
using Microsoft.AspNetCore.Mvc;
using Register.Api.Services;

namespace Register.Api.Controllers;

[ApiController]
[Route("api/register")]
public class RegisterController : ControllerBase
{
    private readonly RegisterQueryService _service;

    public RegisterController(RegisterQueryService service)
    {
        _service = service;
    }

    [HttpGet("entries")]
    public async Task<IActionResult> GetEntries(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] int? subdivisionId,
        [FromQuery] RegisterListSortField sortBy = RegisterListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: "Некорректный период.");
        }

        try
        {
            var entries = await _service.GetByMonthAsync(
                year,
                month,
                subdivisionId,
                sortBy,
                sortDirection,
                cancellationToken);
            return Ok(entries);
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpGet("entries/{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var entry = await _service.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : Ok(entry);
    }
}
