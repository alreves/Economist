using System.Text.Json;
using Economist.Http;
using Microsoft.AspNetCore.Mvc;
using UserSettings.Api.Models;
using UserSettings.Api.Services;

namespace UserSettings.Api.Controllers;

[ApiController]
[Route("api/user-settings")]
public sealed class UserSettingsController : ControllerBase
{
    private readonly IUserSettingService _service;

    public UserSettingsController(IUserSettingService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyDictionary<string, JsonElement>>> GetAll(
        CancellationToken cancellationToken)
    {
        var settings = await _service.GetAllAsync(User.GetUserId(), cancellationToken);
        var result = new Dictionary<string, JsonElement>();
        foreach (var setting in settings)
        {
            using var document = JsonDocument.Parse(setting.Value);
            result[setting.Key] = document.RootElement.Clone();
        }

        return Ok(result);
    }

    [HttpGet("{key}")]
    public async Task<IActionResult> Get(
        string key,
        CancellationToken cancellationToken)
    {
        try
        {
            var setting = await _service.GetAsync(
                User.GetUserId(),
                key,
                cancellationToken);
            return setting is null
                ? NotFound()
                : Content(setting.Value, "application/json");
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpPut("{key}")]
    public async Task<IActionResult> Set(
        string key,
        [FromBody] JsonElement value,
        CancellationToken cancellationToken)
    {
        try
        {
            var setting = await _service.SetAsync(
                User.GetUserId(),
                key,
                value.GetRawText(),
                cancellationToken);
            return Content(setting.Value, "application/json");
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }

    [HttpDelete("{key}")]
    public async Task<IActionResult> Delete(
        string key,
        CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _service.DeleteAsync(
                User.GetUserId(),
                key,
                cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}
