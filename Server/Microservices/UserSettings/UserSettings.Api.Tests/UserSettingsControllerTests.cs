using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserSettings.Api.Controllers;
using UserSettings.Api.Services;
using UserSettings.DataAccess;

namespace UserSettings.Api.Tests;

public class UserSettingsControllerTests : IDisposable
{
    private readonly UserSettingsDbContext _dbContext;
    private readonly UserSettingsController _controller;

    public UserSettingsControllerTests()
    {
        var options = new DbContextOptionsBuilder<UserSettingsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new UserSettingsDbContext(options);
        _controller = new UserSettingsController(new UserSettingService(_dbContext));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("sub", "1"),
                    new Claim("preferred_username", "test-user")
                ], "Test"))
            }
        };
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task Controller_ReturnsFrontendReadyJsonSettings()
    {
        using var valueDocument = JsonDocument.Parse("{\"width\":820,\"height\":610}");

        var setResult = await _controller.Set(
            "popup-size.editor",
            valueDocument.RootElement,
            CancellationToken.None);
        var saved = Assert.IsType<ContentResult>(setResult);
        Assert.Equal("application/json", saved.ContentType);
        using (var savedJson = JsonDocument.Parse(saved.Content!))
        {
            Assert.Equal(820, savedJson.RootElement.GetProperty("width").GetInt32());
        }

        var allResult = await _controller.GetAll(CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(allResult.Result);
        var settings = Assert.IsAssignableFrom<IReadOnlyDictionary<string, JsonElement>>(ok.Value);
        Assert.Equal(610, settings["popup-size.editor"].GetProperty("height").GetInt32());

        var deleteResult = await _controller.Delete("popup-size.editor", CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteResult);
    }
}
