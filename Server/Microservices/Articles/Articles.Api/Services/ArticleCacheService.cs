using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace Articles.Api.Services;

public interface IArticleCacheService
{
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken);

    Task InvalidateAsync(CancellationToken cancellationToken = default);
}

public sealed class ArticleCacheService : IArticleCacheService
{
    private const string VersionKey = "articles:cache:version";
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(10);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDistributedCache _cache;
    private readonly ILogger<ArticleCacheService> _logger;

    public ArticleCacheService(
        IDistributedCache cache,
        ILogger<ArticleCacheService> logger)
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
            var cacheKey = $"articles:{version}:{key}";
            var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (cached is not null)
            {
                var value = JsonSerializer.Deserialize<T>(cached, JsonOptions);
                if (value is not null)
                {
                    return value;
                }
            }

            var result = await factory(cancellationToken);
            if (result is not null)
            {
                await _cache.SetStringAsync(
                    cacheKey,
                    JsonSerializer.Serialize(result, JsonOptions),
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = CacheLifetime
                    },
                    cancellationToken);
            }

            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Article cache read failed for {CacheKey}", key);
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
            _logger.LogError(ex, "Article cache invalidation failed");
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
