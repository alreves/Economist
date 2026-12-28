using Economist.Data.Services;
using Economist.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class UserSettingServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly UserSettingService _service;

    public UserSettingServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new UserSettingService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task Settings_AreIsolatedByUserAndCanBeUpdatedAndDeleted()
    {
        var first = await _service.SetAsync(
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
        var userTwoSettings = await _service.GetAllAsync("user-2");

        Assert.NotNull(userOneSetting);
        Assert.Equal(first.Key, userOneSetting!.Key);
        Assert.Contains("\"width\":900", userOneSetting.Value);
        Assert.Equal(2, await _dbContext.UserSettings.CountAsync());
        Assert.Single(await _service.GetAllAsync("user-1"));
        var userTwoSetting = Assert.Single(userTwoSettings);
        Assert.Contains("\"width\":1000", userTwoSetting.Value);

        var deleted = await _service.DeleteAsync("user-1", "popup-size.task-editor");

        Assert.True(deleted);
        Assert.Null(await _service.GetAsync("user-1", "popup-size.task-editor"));
        Assert.Single(await _service.GetAllAsync("user-2"));
    }
}
