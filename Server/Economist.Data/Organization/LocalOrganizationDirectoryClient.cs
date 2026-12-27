using Economist.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Organization;

public class LocalOrganizationDirectoryClient : IOrganizationDirectoryClient
{
    private readonly EconomistDbContext _dbContext;

    public LocalOrganizationDirectoryClient(EconomistDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Subdivisions
            .AsNoTracking()
            .Where(x => x.Id == id && !x.IsFolder)
            .Select(x => new OrganizationSubdivision(
                x.Id, x.Name, x.IsFolder, x.Description, x.ParentId, x.CreatedAt, x.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Subdivisions
            .AsNoTracking()
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionaryAsync(
                x => x.Id,
                x => new OrganizationSubdivision(
                    x.Id, x.Name, x.IsFolder, x.Description, x.ParentId, x.CreatedAt, x.UpdatedAt),
                cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Subdivisions
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new OrganizationSubdivision(
                x.Id, x.Name, x.IsFolder, x.Description, x.ParentId, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationSubdivisionWorkspace> GetSubdivisionWorkspaceAsync(
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        var all = await _dbContext.Subdivisions
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new OrganizationSubdivision(
                x.Id, x.Name, x.IsFolder, x.Description, x.ParentId, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(cancellationToken);
        var allWithParents = await _dbContext.Subdivisions
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.ParentId, cancellationToken);
        var children = all.Where(x =>
            (parentId is null
                ? allWithParents[x.Id] is null
                : allWithParents[x.Id] == parentId))
            .ToList();
        var path = new List<OrganizationSubdivision>();
        var currentId = parentId;
        var visited = new HashSet<int>();
        while (currentId is int current && visited.Add(current))
        {
            var item = all.FirstOrDefault(x => x.Id == current);
            if (item is null)
            {
                break;
            }

            path.Insert(0, item);
            currentId = allWithParents.GetValueOrDefault(current);
        }

        return new OrganizationSubdivisionWorkspace(children, path, all);
    }

    public async Task<OrganizationCharacteristic?> GetCharacteristicAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.SubdivisionCharacteristics
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new OrganizationCharacteristic(x.Id, x.Name, x.Unit))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.SubdivisionCharacteristics
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new OrganizationCharacteristic(x.Id, x.Name, x.Unit))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationCharacteristicDocumentListItem>> GetCharacteristicDocumentsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.SubdivisionCharacteristicDocuments
            .AsNoTracking()
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .Select(document => new OrganizationCharacteristicDocumentListItem(
                document.Id,
                document.DocumentNumber,
                document.DocumentNumberYear,
                document.EffectiveDate,
                document.CreatedBy,
                document.UpdatedBy))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationCharacteristicDocument?> GetCharacteristicDocumentAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.SubdivisionCharacteristicDocuments
            .AsNoTracking()
            .Include(x => x.Lines)
            .ThenInclude(x => x.Subdivision)
            .Include(x => x.Lines)
            .ThenInclude(x => x.Characteristic)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (document is null)
        {
            return null;
        }

        return new OrganizationCharacteristicDocument(
            document.Id,
            document.DocumentNumber,
            document.DocumentNumberYear,
            document.EffectiveDate,
            document.Lines
                .OrderBy(x => x.Subdivision.Name)
                .ThenBy(x => x.Characteristic.Name)
                .Select(x => new OrganizationCharacteristicDocumentLine(
                    x.Id,
                    x.SubdivisionId,
                    x.Subdivision.Name,
                    x.CharacteristicId,
                    x.Characteristic.Name,
                    x.Characteristic.Unit,
                    x.Value))
                .ToList(),
            document.CreatedAt,
            document.CreatedBy,
            document.UpdatedAt,
            document.UpdatedBy);
    }

    public async Task<IReadOnlyList<OrganizationCharacteristicRegisterEntry>> GetCharacteristicRegisterAsync(
        DateOnly? asOfDate,
        int? subdivisionId = null,
        int? characteristicId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .Include(x => x.DocumentLine)
            .ThenInclude(x => x.Document)
            .Include(x => x.Subdivision)
            .Include(x => x.Characteristic)
            .AsQueryable();
        if (subdivisionId is int subdivision)
        {
            query = query.Where(x => x.SubdivisionId == subdivision);
        }

        if (characteristicId is int characteristic)
        {
            query = query.Where(x => x.CharacteristicId == characteristic);
        }

        var entries = await query
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        if (asOfDate is DateOnly date)
        {
            entries = entries
                .Where(x => x.EffectiveDate <= date)
                .GroupBy(x => new { x.SubdivisionId, x.CharacteristicId })
                .Select(group => group.First())
                .OrderBy(x => x.Subdivision.Name)
                .ThenBy(x => x.Characteristic.Name)
                .ToList();
        }

        return entries.Select(x => new OrganizationCharacteristicRegisterEntry(
            (ulong)x.Id,
            x.DocumentLine.DocumentId,
            x.DocumentLine.Document.DocumentNumber,
            x.SubdivisionId,
            x.Subdivision.Name,
            x.CharacteristicId,
            x.Characteristic.Name,
            x.Unit,
            x.EffectiveDate,
            x.Value)).ToList();
    }

    public async Task<IReadOnlyDictionary<int, decimal>> GetCharacteristicValuesAsync(
        IReadOnlyCollection<int> subdivisionIds,
        int characteristicId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default)
    {
        var entries = await _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .Where(x => x.CharacteristicId == characteristicId
                && subdivisionIds.Contains(x.SubdivisionId)
                && x.EffectiveDate <= asOfDate)
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return entries
            .GroupBy(x => x.SubdivisionId)
            .ToDictionary(group => group.Key, group => group.First().Value);
    }
}
