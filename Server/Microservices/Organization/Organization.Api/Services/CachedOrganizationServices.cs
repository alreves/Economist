using Economist.Documents;
using Organization.Api.Models;

namespace Organization.Api.Services;

public sealed class CachedSubdivisionService : ISubdivisionService
{
    private readonly SubdivisionService _inner;
    private readonly IOrganizationCacheService _cache;

    public CachedSubdivisionService(SubdivisionService inner, IOrganizationCacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<IReadOnlyList<SubdivisionDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync("subdivisions:all", _inner.GetAllAsync, cancellationToken);

    public Task<IReadOnlyList<SubdivisionDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"subdivisions:children:{parentId?.ToString() ?? "root"}",
            token => _inner.GetChildrenAsync(parentId, token),
            cancellationToken);

    public Task<IReadOnlyList<SubdivisionDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"subdivisions:path:{id}",
            token => _inner.GetPathAsync(id, token),
            cancellationToken);

    public Task<SubdivisionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"subdivisions:id:{id}",
            token => _inner.GetByIdAsync(id, token),
            cancellationToken);

    public async Task<SubdivisionDto> CreateAsync(
        SaveSubdivisionDto model,
        CancellationToken cancellationToken = default)
    {
        var result = await _inner.CreateAsync(model, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }

    public async Task<SubdivisionDto?> UpdateAsync(
        int id,
        SaveSubdivisionDto model,
        CancellationToken cancellationToken = default)
    {
        var result = await _inner.UpdateAsync(id, model, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var result = await _inner.DeleteAsync(id, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }
}

public sealed class CachedSubdivisionCharacteristicService : ISubdivisionCharacteristicService
{
    private readonly SubdivisionCharacteristicService _inner;
    private readonly IOrganizationCacheService _cache;

    public CachedSubdivisionCharacteristicService(
        SubdivisionCharacteristicService inner,
        IOrganizationCacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<IReadOnlyList<SubdivisionCharacteristicDto>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync("characteristics:all", _inner.GetAllAsync, cancellationToken);

    public Task<SubdivisionCharacteristicDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"characteristics:id:{id}",
            token => _inner.GetByIdAsync(id, token),
            cancellationToken);

    public async Task<SubdivisionCharacteristicDto> CreateAsync(
        SaveSubdivisionCharacteristicDto model,
        CancellationToken cancellationToken = default)
    {
        var result = await _inner.CreateAsync(model, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }

    public async Task<SubdivisionCharacteristicDto?> UpdateAsync(
        int id,
        SaveSubdivisionCharacteristicDto model,
        CancellationToken cancellationToken = default)
    {
        var result = await _inner.UpdateAsync(id, model, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var result = await _inner.DeleteAsync(id, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }
}

public sealed class CachedSubdivisionCharacteristicDocumentService
    : ISubdivisionCharacteristicDocumentService
{
    private readonly SubdivisionCharacteristicDocumentService _inner;
    private readonly IOrganizationCacheService _cache;

    public CachedSubdivisionCharacteristicDocumentService(
        SubdivisionCharacteristicDocumentService inner,
        IOrganizationCacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<IReadOnlyList<SubdivisionCharacteristicDocumentDto>> GetAllAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"characteristic-documents:all:{subdivisionId}:{characteristicId}:{fromDate}:{toDate}",
            token => _inner.GetAllAsync(
                subdivisionId,
                characteristicId,
                fromDate,
                toDate,
                token),
            cancellationToken);

    public Task<SubdivisionCharacteristicDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"characteristic-documents:id:{id}",
            token => _inner.GetByIdAsync(id, token),
            cancellationToken);

    public Task<IReadOnlyList<SubdivisionCharacteristicDocumentListItemDto>> GetListAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"characteristic-documents:list:{subdivisionId}:{characteristicId}:{fromDate}:{toDate}:{sortBy}:{sortDirection}",
            token => _inner.GetListAsync(
                subdivisionId,
                characteristicId,
                fromDate,
                toDate,
                sortBy,
                sortDirection,
                token),
            cancellationToken);

    public async Task<SubdivisionCharacteristicDocumentDto> CreateAsync(
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var result = await _inner.CreateAsync(model, cancellationToken, createdBy);
        await _cache.InvalidateAsync();
        return result;
    }

    public async Task<SubdivisionCharacteristicDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        var result = await _inner.UpdateAsync(id, model, cancellationToken, updatedBy);
        await _cache.InvalidateAsync();
        return result;
    }

    public async Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var result = await _inner.DeleteAsync(id, cancellationToken);
        await _cache.InvalidateAsync();
        return result;
    }
}

public sealed class CachedSubdivisionCharacteristicRegisterService
    : ISubdivisionCharacteristicRegisterService
{
    private readonly SubdivisionCharacteristicRegisterService _inner;
    private readonly IOrganizationCacheService _cache;

    public CachedSubdivisionCharacteristicRegisterService(
        SubdivisionCharacteristicRegisterService inner,
        IOrganizationCacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<IReadOnlyList<SubdivisionCharacteristicRegisterEntryDto>> GetAsync(
        DateOnly? asOfDate = null,
        int? subdivisionId = null,
        int? characteristicId = null,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        DateOnly? fromDate = null,
        DateOnly? toDate = null) =>
        _cache.GetOrCreateAsync(
            $"characteristic-register:{asOfDate}:{fromDate}:{toDate}:{subdivisionId}:{characteristicId}:{sortBy}:{sortDirection}",
            token => _inner.GetAsync(
                asOfDate,
                subdivisionId,
                characteristicId,
                sortBy,
                sortDirection,
                token,
                fromDate,
                toDate),
            cancellationToken);

    public Task<SubdivisionCharacteristicRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _cache.GetOrCreateAsync(
            $"characteristic-register:id:{id}",
            token => _inner.GetByIdAsync(id, token),
            cancellationToken);
}
