using Articles.Api.Models;

namespace Articles.Api.Services;

public sealed class CachedIncomeExpensesItemService : IIncomeExpensesItemService
{
    private readonly IncomeExpensesItemService _inner;
    private readonly IArticleCacheService _cache;

    public CachedIncomeExpensesItemService(
        IncomeExpensesItemService inner,
        IArticleCacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<IReadOnlyList<IncomeExpensesItemDto>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync("all", _inner.GetAllAsync, cancellationToken);

    public Task<IReadOnlyList<IncomeExpensesItemDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"children:{parentId?.ToString() ?? "root"}",
            token => _inner.GetChildrenAsync(parentId, token),
            cancellationToken);

    public Task<IReadOnlyList<IncomeExpensesItemDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"path:{id}",
            token => _inner.GetPathAsync(id, token),
            cancellationToken);

    public Task<IncomeExpensesItemDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"id:{id}",
            token => _inner.GetByIdAsync(id, token),
            cancellationToken);

    public async Task<IncomeExpensesItemDto> CreateAsync(
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default)
    {
        var created = await _inner.CreateAsync(model, cancellationToken);
        await _cache.InvalidateAsync(cancellationToken);
        return created;
    }

    public async Task<IncomeExpensesItemDto?> UpdateAsync(
        int id,
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default)
    {
        var updated = await _inner.UpdateAsync(id, model, cancellationToken);
        if (updated is not null)
        {
            await _cache.InvalidateAsync(cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var deleted = await _inner.DeleteAsync(id, cancellationToken);
        if (deleted)
        {
            await _cache.InvalidateAsync(cancellationToken);
        }

        return deleted;
    }
}
