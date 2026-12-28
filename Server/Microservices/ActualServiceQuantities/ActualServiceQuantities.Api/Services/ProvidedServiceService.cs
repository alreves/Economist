using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Services;

public sealed class ProvidedServiceService : IProvidedServiceService
{
    private readonly ActualServiceQuantitiesDbContext _dbContext;

    public ProvidedServiceService(ActualServiceQuantitiesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProvidedServiceDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.ProvidedServices
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<ProvidedServiceDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.ProvidedServices
            .AsNoTracking()
            .Where(x => x.ParentId == parentId)
            .OrderByDescending(x => x.IsFolder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<ProvidedServiceDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var path = new List<ProvidedService>();
        int? currentId = id;
        var visited = new HashSet<int>();
        while (currentId is int current && visited.Add(current))
        {
            var item = await _dbContext.ProvidedServices
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == current, cancellationToken);
            if (item is null)
            {
                return null;
            }

            path.Insert(0, item);
            currentId = item.ParentId;
        }

        return path.Select(MapToDto).ToList();
    }

    public async Task<ProvidedServiceDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.ProvidedServices
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? null : MapToDto(item);
    }

    public async Task<ProvidedServiceDto> CreateAsync(
        SaveProvidedServiceDto model,
        CancellationToken cancellationToken = default)
    {
        var name = ValidateName(model.Name);
        await EnsureParentIsFolderAsync(model.ParentId, cancellationToken);
        var item = new ProvidedService
        {
            Name = name,
            IsFolder = model.IsFolder,
            ParentId = model.ParentId,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.ProvidedServices.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(item);
    }

    public async Task<ProvidedServiceDto?> UpdateAsync(
        int id,
        SaveProvidedServiceDto model,
        CancellationToken cancellationToken = default)
    {
        var name = ValidateName(model.Name);
        if (model.ParentId == id)
        {
            throw new ArgumentException(
                "Группа не может быть родителем самой себя.",
                nameof(model.ParentId));
        }

        await EnsureParentIsFolderAsync(model.ParentId, cancellationToken);
        if (model.ParentId is int parentId
            && await IsDescendantAsync(id, parentId, cancellationToken))
        {
            throw new ArgumentException(
                "Группу нельзя переместить внутрь её дочерней группы.",
                nameof(model.ParentId));
        }

        var item = await _dbContext.ProvidedServices.FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (item is null)
        {
            return null;
        }

        if (item.IsFolder
            && !model.IsFolder
            && await _dbContext.ProvidedServices.AnyAsync(
                x => x.ParentId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя преобразовать группу с вложенными элементами в услугу.");
        }

        if (!item.IsFolder
            && model.IsFolder
            && await _dbContext.ActualServiceQuantityDocuments.AnyAsync(
                x => x.ProvidedServiceId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя преобразовать услугу, используемую в документах, в группу.");
        }

        item.Name = name;
        item.IsFolder = model.IsFolder;
        item.ParentId = model.ParentId;
        item.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(item);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var allItems = await _dbContext.ProvidedServices.ToListAsync(cancellationToken);
        if (allItems.All(x => x.Id != id))
        {
            return false;
        }

        var ids = new HashSet<int>();
        CollectDescendantIds(id, allItems, ids);
        var isUsed = await _dbContext.ActualServiceQuantityDocuments.AnyAsync(
            x => ids.Contains(x.ProvidedServiceId),
            cancellationToken);
        if (isUsed)
        {
            throw new InvalidOperationException(
                "Нельзя удалить услуги, которые уже используются в документах.");
        }

        _dbContext.ProvidedServices.RemoveRange(allItems.Where(x => ids.Contains(x.Id)));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureParentIsFolderAsync(
        int? parentId,
        CancellationToken cancellationToken)
    {
        if (parentId is null)
        {
            return;
        }

        var parent = await _dbContext.ProvidedServices
            .AsNoTracking()
            .Where(x => x.Id == parentId.Value)
            .Select(x => new { x.IsFolder })
            .FirstOrDefaultAsync(cancellationToken);
        if (parent is null)
        {
            throw new ArgumentException(
                "Родительская группа не найдена.",
                nameof(parentId));
        }

        if (!parent.IsFolder)
        {
            throw new ArgumentException(
                "Родителем может быть только группа услуг.",
                nameof(parentId));
        }
    }

    private async Task<bool> IsDescendantAsync(
        int id,
        int ancestorId,
        CancellationToken cancellationToken)
    {
        int? currentId = ancestorId;
        var visited = new HashSet<int>();
        while (currentId is int current && visited.Add(current))
        {
            if (current == id)
            {
                return true;
            }

            currentId = await _dbContext.ProvidedServices
                .AsNoTracking()
                .Where(x => x.Id == current)
                .Select(x => x.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return false;
    }

    private static void CollectDescendantIds(
        int id,
        List<ProvidedService> allItems,
        HashSet<int> ids)
    {
        if (!ids.Add(id))
        {
            return;
        }

        foreach (var child in allItems.Where(x => x.ParentId == id))
        {
            CollectDescendantIds(child.Id, allItems, ids);
        }
    }

    private static string ValidateName(string? name)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Укажите наименование услуги или группы.", nameof(name));
        }

        if (normalized.Length > 200)
        {
            throw new ArgumentException(
                "Наименование не должно превышать 200 символов.",
                nameof(name));
        }

        return normalized;
    }

    private static ProvidedServiceDto MapToDto(ProvidedService item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        IsFolder = item.IsFolder,
        ParentId = item.ParentId,
        CreatedAt = item.CreatedAt,
        UpdatedAt = item.UpdatedAt
    };
}
