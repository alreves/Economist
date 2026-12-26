using Economist.Data.Models;

namespace Economist.Data.Services;

public interface IUserSettingService
{
    Task<IReadOnlyList<UserSettingDto>> GetAllAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<UserSettingDto?> GetAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default);

    Task<UserSettingDto> SetAsync(
        string userId,
        string key,
        string value,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default);
}
