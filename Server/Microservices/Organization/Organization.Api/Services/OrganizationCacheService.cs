using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace Organization.Api.Services;

public interface IOrganizationCacheService
{
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken);

    Task InvalidateAsync(CancellationToken cancellationToken = default);
}

public sealed class OrganizationCacheService : IOrganizationCacheService
{
    private const string VersionKey = "organization:cache:version";
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(10);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;
    private readonly ILogger<OrganizationCacheService> _logger;

    public OrganizationCacheService(
        IDistributedCache cache,
        ILogger<OrganizationCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken)
    {
        try
        {
            var version = await GetVersionAsync(cancellationToken);
            var cacheKey = $"organization:{version}:{key}";
            var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (cached is not null)
            {
                var deserialized = JsonSerializer.Deserialize<T>(cached, JsonOptions);
                if (deserialized is not null)
                {
                    return deserialized;
                }
            }

            var value = await factory(cancellationToken);
            if (value is not null)
            {
                await _cache.SetStringAsync(
                    cacheKey,
                    JsonSerializer.Serialize(value, JsonOptions),
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = CacheLifetime
                    },
                    cancellationToken);
            }

            return value;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Organization cache read failed for {CacheKey}", key);
            return await factory(cancellationToken);
        }
    }

    public async Task InvalidateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.SetStringAsync(
                VersionKey,
                Guid.NewGuid().ToString("N"),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Organization cache invalidation failed");
        }
    }

    private async Task<string> GetVersionAsync(CancellationToken cancellationToken)
    {
        var version = await _cache.GetStringAsync(VersionKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        version = Guid.NewGuid().ToString("N");
        await _cache.SetStringAsync(VersionKey, version, cancellationToken);
        return version;
    }
}
