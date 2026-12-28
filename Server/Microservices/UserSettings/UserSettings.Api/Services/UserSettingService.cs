using System.Text;
using Microsoft.EntityFrameworkCore;
using UserSettings.Api.Models;
using UserSettings.DataAccess;
using UserSettings.DataAccess.Entities;

namespace UserSettings.Api.Services;

public class UserSettingService : IUserSettingService
{
    private const int MaxValueBytes = 100_000;

    private readonly UserSettingsDbContext _dbContext;

    public UserSettingService(UserSettingsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<UserSettingDto>> GetAllAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var settings = await _dbContext.UserSettings
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Key)
            .ToListAsync(cancellationToken);

        return settings.Select(MapToDto).ToList();
    }

    public async Task<UserSettingDto?> GetAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        var normalizedKey = NormalizeKey(key);
        var setting = await _dbContext.UserSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.UserId == userId && x.Key == normalizedKey,
                cancellationToken);

        return setting is null ? null : MapToDto(setting);
    }

    public async Task<UserSettingDto> SetAsync(
        string userId,
        string key,
        string value,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        var normalizedKey = NormalizeKey(key);
        ValidateValue(value);
        var now = DateTime.UtcNow;
        var setting = await _dbContext.UserSettings
            .FirstOrDefaultAsync(
                x => x.UserId == userId && x.Key == normalizedKey,
                cancellationToken);

        if (setting is null)
        {
            setting = new UserSetting
            {
                UserId = userId,
                Key = normalizedKey,
                Value = value,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.UserSettings.Add(setting);
        }
        else
        {
            setting.Value = value;
            setting.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(setting);
    }

    public async Task<bool> DeleteAsync(
        string userId,
        string key,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        var normalizedKey = NormalizeKey(key);
        var setting = await _dbContext.UserSettings
            .FirstOrDefaultAsync(
                x => x.UserId == userId && x.Key == normalizedKey,
                cancellationToken);

        if (setting is null)
        {
            return false;
        }

        _dbContext.UserSettings.Remove(setting);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static string NormalizeKey(string key)
    {
        var normalized = key?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Ключ настройки обязателен.", nameof(key));
        }

        if (normalized.Length > 200)
        {
            throw new ArgumentException(
                "Ключ настройки не должен превышать 200 символов.",
                nameof(key));
        }

        if (normalized.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Ключ настройки содержит недопустимые символы.",
                nameof(key));
        }

        return normalized;
    }

    private static void ValidateUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Идентификатор пользователя обязателен.", nameof(userId));
        }

        if (userId.Length > 200)
        {
            throw new ArgumentException(
                "Идентификатор пользователя не должен превышать 200 символов.",
                nameof(userId));
        }
    }

    private static void ValidateValue(string value)
    {
        if (value is null)
        {
            throw new ArgumentException("Значение настройки обязательно.", nameof(value));
        }

        if (Encoding.UTF8.GetByteCount(value) > MaxValueBytes)
        {
            throw new ArgumentException(
                "Значение настройки слишком большое.",
                nameof(value));
        }
    }

    private static UserSettingDto MapToDto(UserSetting setting) => new()
    {
        Key = setting.Key,
        Value = setting.Value,
        UpdatedAt = setting.UpdatedAt
    };
}
