using Articles.Api.Models;
using Articles.DataAccess;
using Articles.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Articles.Api.Services;

public sealed class IncomeExpensesItemService : IIncomeExpensesItemService
{
    private readonly ArticlesDbContext _dbContext;

    public IncomeExpensesItemService(ArticlesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.IncomeExpensesItems
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.IncomeExpensesItems
            .AsNoTracking()
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var path = new List<IncomeExpensesItem>();
        int? currentId = id;
        var visited = new HashSet<int>();
        while (currentId is int current && visited.Add(current))
        {
            var item = await _dbContext.IncomeExpensesItems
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

    public async Task<IncomeExpensesItemDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.IncomeExpensesItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? null : MapToDto(item);
    }

    public async Task<IncomeExpensesItemDto> CreateAsync(
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default)
    {
        ValidateType(model.IsFolder, model.TypeId);
        await EnsureParentExistsAsync(model.ParentId, cancellationToken);
        var item = new IncomeExpensesItem
        {
            Name = model.Name.Trim(),
            IsFolder = model.IsFolder,
            TypeId = model.TypeId,
            ParentId = model.ParentId,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.IncomeExpensesItems.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(item);
    }

    public async Task<IncomeExpensesItemDto?> UpdateAsync(
        int id,
        SaveIncomeExpensesItemDto model,
        CancellationToken cancellationToken = default)
    {
        ValidateType(model.IsFolder, model.TypeId);
        if (model.ParentId == id)
        {
            throw new ArgumentException("Элемент не может быть собственным родителем.", nameof(model.ParentId));
        }

        await EnsureParentExistsAsync(model.ParentId, cancellationToken);
        if (model.ParentId is int parentId && await IsDescendantAsync(id, parentId, cancellationToken))
        {
            throw new ArgumentException(
                "Элемент нельзя переместить внутрь дочернего элемента.",
                nameof(model.ParentId));
        }

        var item = await _dbContext.IncomeExpensesItems.FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (item is null)
        {
            return null;
        }

        item.Name = model.Name.Trim();
        item.IsFolder = model.IsFolder;
        item.TypeId = model.TypeId;
        item.ParentId = model.ParentId;
        item.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(item);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var allItems = await _dbContext.IncomeExpensesItems.ToListAsync(cancellationToken);
        if (allItems.All(x => x.Id != id))
        {
            return false;
        }

        var ids = new HashSet<int>();
        CollectDescendantIds(id, allItems, ids);
        _dbContext.IncomeExpensesItems.RemoveRange(allItems.Where(x => ids.Contains(x.Id)));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureParentExistsAsync(
        int? parentId,
        CancellationToken cancellationToken)
    {
        if (parentId is int id
            && !await _dbContext.IncomeExpensesItems.AnyAsync(x => x.Id == id, cancellationToken))
        {
            throw new ArgumentException("Родительский элемент не найден.", nameof(parentId));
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

            currentId = await _dbContext.IncomeExpensesItems
                .AsNoTracking()
                .Where(x => x.Id == current)
                .Select(x => x.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return false;
    }

    private static void CollectDescendantIds(
        int id,
        List<IncomeExpensesItem> allItems,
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

    private static void ValidateType(bool isFolder, IncomeExpensesTypes? type)
    {
        if (isFolder)
        {
            if (type is not null)
            {
                throw new ArgumentException("У папки не может быть типа дохода или расхода.", nameof(type));
            }

            return;
        }

        if (type is null || !Enum.IsDefined(type.Value))
        {
            throw new ArgumentException("Для статьи нужно указать тип.", nameof(type));
        }
    }

    private static IncomeExpensesItemDto MapToDto(IncomeExpensesItem item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        IsFolder = item.IsFolder,
        TypeId = item.TypeId,
        ParentId = item.ParentId,
        CreatedAt = item.CreatedAt,
        UpdatedAt = item.UpdatedAt
    };
}
