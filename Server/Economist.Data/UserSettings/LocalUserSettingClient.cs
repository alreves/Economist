using Economist.Data.Models;
using Economist.Data.Services;

namespace Economist.Data.UserSettings;

public sealed class LocalUserSettingClient : IUserSettingClient
{
    private readonly IUserSettingService _service;

    public LocalUserSettingClient(IUserSettingService service)
    {
        _service = service;
    }

    public Task<IReadOnlyList<UserSettingDto>> GetAllAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        _service.GetAllAsync(userId, cancellationToken);

    public Task<UserSettingDto?> GetAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default) =>
        _service.GetAsync(userId, key, cancellationToken);

    public Task<UserSettingDto> SetAsync(
        string userId,
        string key,
        string value,
        CancellationToken cancellationToken = default) =>
        _service.SetAsync(userId, key, value, cancellationToken);

    public Task<bool> DeleteAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default) =>
        _service.DeleteAsync(userId, key, cancellationToken);
}
