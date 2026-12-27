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
            .Select(x => new OrganizationSubdivision(x.Id, x.Name, x.IsFolder))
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
                x => new OrganizationSubdivision(x.Id, x.Name, x.IsFolder),
                cancellationToken);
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
