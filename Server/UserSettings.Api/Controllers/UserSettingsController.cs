using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using UserSettings.Api.Extensions;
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
    public async Task<ActionResult<IReadOnlyList<UserSettingDto>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(User.GetUserId(), cancellationToken));

    [HttpGet("{key}")]
    public async Task<ActionResult<UserSettingDto>> Get(
        string key,
        CancellationToken cancellationToken)
    {
        try
        {
            var setting = await _service.GetAsync(
                User.GetUserId(),
                key,
                cancellationToken);
            return setting is null ? NotFound() : Ok(setting);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{key}")]
    public async Task<ActionResult<UserSettingDto>> Set(
        string key,
        [FromBody] JsonElement value,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SetAsync(
                User.GetUserId(),
                key,
                value.GetRawText(),
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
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
            return BadRequest(new { error = ex.Message });
        }
    }
}
