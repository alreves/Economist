using Articles.Api.Models;
using Articles.Api.Services;
using Articles.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;

namespace Articles.Api.Tests;

public class ArticleCacheTests
{
    [Fact]
    public async Task CachedService_InvalidatesVersionAfterMutation()
    {
        var options = new DbContextOptionsBuilder<ArticlesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new ArticlesDbContext(options);
        var cacheStore = new MemoryDistributedCacheStore();
        var cache = new ArticleCacheService(
            cacheStore,
            NullLogger<ArticleCacheService>.Instance);
        var service = new CachedIncomeExpensesItemService(
            new IncomeExpensesItemService(dbContext),
            cache);

        var initial = await service.GetAllAsync();
        Assert.Empty(initial);
        var versionBefore = await cacheStore.GetVersionAsync();
        Assert.NotNull(versionBefore);
        Assert.Contains(
            cacheStore.Keys,
            key => key.StartsWith($"articles:{versionBefore}:all", StringComparison.Ordinal));

        var created = await service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Аренда",
            TypeId = Articles.DataAccess.Entities.IncomeExpensesTypes.Expenses
        });
        var versionAfter = await cacheStore.GetVersionAsync();

        Assert.NotEqual(versionBefore, versionAfter);
        var updated = await service.GetAllAsync();
        Assert.Equal(created.Id, Assert.Single(updated).Id);
        Assert.Contains(
            cacheStore.Keys,
            key => key.StartsWith($"articles:{versionAfter}:all", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CachedService_InvalidatesVersionAfterUpdateAndDelete()
    {
        var options = new DbContextOptionsBuilder<ArticlesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new ArticlesDbContext(options);
        var cacheStore = new MemoryDistributedCacheStore();
        var cache = new ArticleCacheService(
            cacheStore,
            NullLogger<ArticleCacheService>.Instance);
        var service = new CachedIncomeExpensesItemService(
            new IncomeExpensesItemService(dbContext),
            cache);
        var created = await service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Аренда",
            TypeId = Articles.DataAccess.Entities.IncomeExpensesTypes.Expenses
        });
        Assert.Single(await service.GetAllAsync());
        var versionBeforeUpdate = await cacheStore.GetVersionAsync();

        var updated = await service.UpdateAsync(created.Id, new SaveIncomeExpensesItemDto
        {
            Name = "Аренда помещений",
            TypeId = Articles.DataAccess.Entities.IncomeExpensesTypes.Expenses
        });

        Assert.NotNull(updated);
        var versionAfterUpdate = await cacheStore.GetVersionAsync();
        Assert.NotEqual(versionBeforeUpdate, versionAfterUpdate);
        Assert.Equal(
            "Аренда помещений",
            Assert.Single(await service.GetAllAsync()).Name);

        Assert.True(await service.DeleteAsync(created.Id));
        var versionAfterDelete = await cacheStore.GetVersionAsync();
        Assert.NotEqual(versionAfterUpdate, versionAfterDelete);
        Assert.Empty(await service.GetAllAsync());
    }

    private sealed class MemoryDistributedCacheStore : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

        public IReadOnlyCollection<string> Keys => _values.Keys;

        public Task<string?> GetVersionAsync() =>
            Task.FromResult(_values.TryGetValue("articles:cache:version", out var value)
                ? System.Text.Encoding.UTF8.GetString(value)
                : null);

        public byte[]? Get(string key) =>
            _values.TryGetValue(key, out var value) ? value : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
            Task.FromResult(Get(key));

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            _values[key] = value;

        public Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }

        public void Refresh(string key)
        {
        }

        public Task RefreshAsync(string key, CancellationToken token = default) =>
            Task.CompletedTask;

        public void Remove(string key) => _values.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }
    }
}
