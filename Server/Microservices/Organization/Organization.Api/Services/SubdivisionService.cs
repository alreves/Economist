using Organization.Api.Models;
using Organization.DataAccess;
using Organization.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Organization.Api.Services;

public class SubdivisionService : ISubdivisionService
{
    private readonly OrganizationDbContext _dbContext;

    public SubdivisionService(OrganizationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SubdivisionDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await _dbContext.Subdivisions
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return subdivisions.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<SubdivisionDto>> GetChildrenAsync(
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        var subdivisions = await _dbContext.Subdivisions
            .AsNoTracking()
            .Where(x => x.ParentId == parentId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return subdivisions.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<SubdivisionDto>?> GetPathAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var path = new List<Subdivision>();
        var currentId = (int?)id;
        var visited = new HashSet<int>();

        while (currentId is int current)
        {
            if (!visited.Add(current))
            {
                break;
            }

            var subdivision = await _dbContext.Subdivisions
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == current, cancellationToken);

            if (subdivision is null)
            {
                return null;
            }

            path.Insert(0, subdivision);
            currentId = subdivision.ParentId;
        }

        return path.Select(MapToDto).ToList();
    }

    public async Task<SubdivisionDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var subdivision = await _dbContext.Subdivisions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return subdivision is null ? null : MapToDto(subdivision);
    }

    public async Task<SubdivisionDto> CreateAsync(
        SaveSubdivisionDto model,
        CancellationToken cancellationToken = default)
    {
        var name = NormalizeName(model.Name);
        await EnsureParentIsFolderAsync(model.ParentId, cancellationToken);
        await EnsureNameIsUniqueAsync(
            name,
            model.IsFolder,
            null,
            cancellationToken);

        var subdivision = new Subdivision
        {
            Name = name,
            Description = model.Description,
            IsFolder = model.IsFolder,
            ParentId = model.ParentId,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Subdivisions.Add(subdivision);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(subdivision);
    }

    public async Task<SubdivisionDto?> UpdateAsync(
        int id,
        SaveSubdivisionDto model,
        CancellationToken cancellationToken = default)
    {
        var subdivision = await _dbContext.Subdivisions
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (subdivision is null)
        {
            return null;
        }

        var name = NormalizeName(model.Name);

        if (model.ParentId == id)
        {
            throw new ArgumentException(
                "Подразделение не может быть родителем само для себя.",
                nameof(model.ParentId));
        }

        await EnsureParentIsFolderAsync(model.ParentId, cancellationToken);
        await EnsureNameIsUniqueAsync(
            name,
            model.IsFolder,
            id,
            cancellationToken);

        if (model.ParentId is int parentId
            && await IsDescendantAsync(id, parentId, cancellationToken))
        {
            throw new ArgumentException(
                "Группу нельзя переместить внутрь собственной подгруппы.",
                nameof(model.ParentId));
        }

        if (!model.IsFolder
            && await _dbContext.Subdivisions.AnyAsync(
                x => x.ParentId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя превратить группу с вложенными элементами в подразделение.");
        }

        if (subdivision.IsFolder != model.IsFolder
            && await HasAnyReferencesAsync([id], cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя изменить вид подразделения, которое уже используется в документах или регистрах.");
        }

        subdivision.Name = name;
        subdivision.Description = model.Description;
        subdivision.IsFolder = model.IsFolder;
        subdivision.ParentId = model.ParentId;
        subdivision.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(subdivision);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var allSubdivisions = await _dbContext.Subdivisions
            .ToListAsync(cancellationToken);

        if (allSubdivisions.All(x => x.Id != id))
        {
            return false;
        }

        var idsToDelete = new HashSet<int>();
        CollectDescendantIds(id, allSubdivisions, idsToDelete);

        if (await HasAnyReferencesAsync(idsToDelete, cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить подразделение или группу, которые используются в документах или регистрах.");
        }

        _dbContext.Subdivisions.RemoveRange(
            allSubdivisions.Where(x => idsToDelete.Contains(x.Id)));
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureParentIsFolderAsync(
        int? parentId,
        CancellationToken cancellationToken)
    {
        if (parentId is not int id)
        {
            return;
        }

        var parent = await _dbContext.Subdivisions
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.IsFolder })
            .FirstOrDefaultAsync(cancellationToken);

        if (parent is null)
        {
            throw new ArgumentException("Родительская группа не найдена.", nameof(parentId));
        }

        if (!parent.IsFolder)
        {
            throw new ArgumentException(
                "Родителем может быть только группа подразделений.",
                nameof(parentId));
        }
    }

    private async Task EnsureNameIsUniqueAsync(
        string name,
        bool isFolder,
        int? exceptId,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.ToLower();
        var exists = await _dbContext.Subdivisions.AnyAsync(
            x => x.IsFolder == isFolder
                && x.Name.ToLower() == normalizedName
                && (!exceptId.HasValue || x.Id != exceptId.Value),
            cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException(isFolder
                ? "Группа с таким наименованием уже существует."
                : "Подразделение с таким наименованием уже существует.");
        }
    }

    private static string NormalizeName(string? name)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException(
                "Укажите наименование группы или подразделения.",
                nameof(name));
        }

        if (normalized.Length > 200)
        {
            throw new ArgumentException(
                "Наименование не должно превышать 200 символов.",
                nameof(name));
        }

        return normalized;
    }

    private async Task<bool> IsDescendantAsync(
        int id,
        int ancestorId,
        CancellationToken cancellationToken)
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

            currentId = await _dbContext.Subdivisions
                .AsNoTracking()
                .Where(x => x.Id == current)
                .Select(x => x.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return false;
    }

    private async Task<bool> HasAnyReferencesAsync(
        IReadOnlyCollection<int> subdivisionIds,
        CancellationToken cancellationToken)
    {
        return await _dbContext.SubdivisionCharacteristicRegisterEntries.AnyAsync(
                x => subdivisionIds.Contains(x.SubdivisionId),
                cancellationToken);
    }

    private static void CollectDescendantIds(
        int id,
        List<Subdivision> allSubdivisions,
        HashSet<int> idsToDelete)
    {
        if (!idsToDelete.Add(id))
        {
            return;
        }

        foreach (var child in allSubdivisions.Where(x => x.ParentId == id))
        {
            CollectDescendantIds(child.Id, allSubdivisions, idsToDelete);
        }
    }

    private static SubdivisionDto MapToDto(Subdivision subdivision) => new()
    {
        Id = subdivision.Id,
        Name = subdivision.Name,
        Description = subdivision.Description,
        IsFolder = subdivision.IsFolder,
        ParentId = subdivision.ParentId,
        CreatedAt = subdivision.CreatedAt,
        UpdatedAt = subdivision.UpdatedAt
    };
}
