using Microsoft.EntityFrameworkCore;
using UserSettings.Api.Services;
using UserSettings.DataAccess;

namespace UserSettings.Api.Tests;

public class UserSettingServiceTests : IDisposable
{
    private readonly UserSettingsDbContext _dbContext;
    private readonly UserSettingService _service;

    public UserSettingServiceTests()
    {
        var options = new DbContextOptionsBuilder<UserSettingsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new UserSettingsDbContext(options);
        _service = new UserSettingService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task Settings_AreIsolatedByUserAndCanBeUpdatedAndDeleted()
    {
        await _service.SetAsync(
            "user-1",
            "popup-size.task-editor",
            "{\"width\":800,\"height\":600}");
        await _service.SetAsync(
            "user-2",
            "popup-size.task-editor",
            "{\"width\":1000,\"height\":700}");
        await _service.SetAsync(
            "user-1",
            "popup-size.task-editor",
            "{\"width\":900,\"height\":650}");

        var userOneSetting = await _service.GetAsync("user-1", "popup-size.task-editor");
        var userTwoSetting = Assert.Single(await _service.GetAllAsync("user-2"));

        Assert.NotNull(userOneSetting);
        Assert.Contains("\"width\":900", userOneSetting!.Value);
        Assert.Contains("\"width\":1000", userTwoSetting.Value);
        Assert.Equal(2, await _dbContext.UserSettings.CountAsync());

        Assert.True(await _service.DeleteAsync("user-1", "popup-size.task-editor"));
        Assert.Null(await _service.GetAsync("user-1", "popup-size.task-editor"));
        Assert.Single(await _service.GetAllAsync("user-2"));
    }

    [Fact]
    public async Task SetAsync_Throws_WhenValueIsTooLarge()
    {
        var value = "\"" + new string('x', 100_000) + "\"";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SetAsync("user-1", "large-setting", value));
    }
}
