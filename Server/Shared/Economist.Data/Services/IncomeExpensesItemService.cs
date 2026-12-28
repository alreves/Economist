using Economist.Data.Models;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Services;

public class IncomeExpensesItemService : IIncomeExpensesItemService
{
    private readonly EconomistDbContext _dbContext;

    public IncomeExpensesItemService(EconomistDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.IncomeExpensesItems
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return items.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>> GetChildrenAsync(int? parentId, CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.IncomeExpensesItems
            .AsNoTracking()
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return items.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<IncomeExpensesItemDto>?> GetPathAsync(int id, CancellationToken cancellationToken = default)
    {
        var path = new List<IncomeExpensesItem>();
        var currentId = (int?)id;
        var visited = new HashSet<int>();

        while (currentId is int current)
        {
            if (!visited.Add(current))
            {
                break;
            }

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

    public async Task<IncomeExpensesItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.IncomeExpensesItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return item is null ? null : MapToDto(item);
    }

    public async Task<IncomeExpensesItemDto> CreateAsync(SaveIncomeExpensesItemDto model, CancellationToken cancellationToken = default)
    {
        ValidateType(model.IsFolder, model.TypeId);
        await EnsureParentExistsAsync(model.ParentId, cancellationToken);

        var item = new IncomeExpensesItem
        {
            Name = model.Name,
            IsFolder = model.IsFolder,
            TypeId = model.TypeId,
            ParentId = model.ParentId,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.IncomeExpensesItems.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(item);
    }

    public async Task<IncomeExpensesItemDto?> UpdateAsync(int id, SaveIncomeExpensesItemDto model, CancellationToken cancellationToken = default)
    {
        ValidateType(model.IsFolder, model.TypeId);

        if (model.ParentId == id)
        {
            throw new ArgumentException("Элемент не может быть собственным родителем.", nameof(model.ParentId));
        }

        await EnsureParentExistsAsync(model.ParentId, cancellationToken);

        if (model.ParentId is int parentId && await IsDescendantAsync(id, parentId, cancellationToken))
        {
            throw new ArgumentException("Элемент нельзя переместить внутрь дочернего элемента.", nameof(model.ParentId));
        }

        var item = await _dbContext.IncomeExpensesItems
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
        {
            return null;
        }

        var hasRecords = await HasReferencesAsync([id], cancellationToken);

        if (hasRecords && (item.IsFolder != model.IsFolder || item.TypeId != model.TypeId))
        {
            throw new InvalidOperationException(
                "Нельзя изменить вид или превратить в папку статью, по которой уже зарегистрированы доходы или расходы.");
        }

        item.Name = model.Name;
        item.IsFolder = model.IsFolder;
        item.TypeId = model.TypeId;
        item.ParentId = model.ParentId;
        item.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(item);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var allItems = await _dbContext.IncomeExpensesItems
            .ToListAsync(cancellationToken);

        if (allItems.All(x => x.Id != id))
        {
            return false;
        }

        var idsToDelete = new HashSet<int>();
        CollectDescendantIds(id, allItems, idsToDelete);

        if (await HasReferencesAsync(idsToDelete, cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить статью, по которой уже зарегистрированы доходы или расходы.");
        }

        _dbContext.IncomeExpensesItems.RemoveRange(allItems.Where(x => idsToDelete.Contains(x.Id)));
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureParentExistsAsync(int? parentId, CancellationToken cancellationToken)
    {
        if (parentId is int id && !await _dbContext.IncomeExpensesItems.AnyAsync(x => x.Id == id, cancellationToken))
        {
            throw new ArgumentException("Родительский элемент не найден.", nameof(parentId));
        }
    }

    private async Task<bool> IsDescendantAsync(int id, int ancestorId, CancellationToken cancellationToken)
    {
        var currentId = (int?)ancestorId;
        var visited = new HashSet<int>();

        while (currentId is int current)
        {
            if (current == id)
            {
                return true;
            }

            if (!visited.Add(current))
            {
                return false;
            }

            currentId = await _dbContext.IncomeExpensesItems
                .AsNoTracking()
                .Where(x => x.Id == current)
                .Select(x => x.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return false;
    }

    private async Task<bool> HasReferencesAsync(
        IReadOnlyCollection<int> articleIds,
        CancellationToken cancellationToken)
    {
        return await _dbContext.IncomeExpensesRegisterEntries.AnyAsync(
                x => articleIds.Contains(x.ArticleId),
                cancellationToken)
            || await _dbContext.IncomeExpensesInputLines.AnyAsync(
                x => articleIds.Contains(x.ArticleId),
                cancellationToken)
            || await _dbContext.ConditionallyFixedExpenseDocuments.AnyAsync(
                x => articleIds.Contains(x.ArticleId),
                cancellationToken);
    }

    private static void CollectDescendantIds(int id, List<IncomeExpensesItem> allItems, HashSet<int> idsToDelete)
    {
        idsToDelete.Add(id);

        foreach (var child in allItems.Where(x => x.ParentId == id))
        {
            CollectDescendantIds(child.Id, allItems, idsToDelete);
        }
    }

    private static void ValidateType(bool isFolder, IncomeExpensesTypes? type)
    {
        if (isFolder)
        {
            if (type is not null)
            {
                throw new ArgumentException("У папки не может быть типа «Доход» или «Расход».", nameof(type));
            }

            return;
        }

        if (type is null || !Enum.IsDefined(type.Value))
        {
            throw new ArgumentException("Для элемента, не являющегося папкой, нужно указать тип.", nameof(type));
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
