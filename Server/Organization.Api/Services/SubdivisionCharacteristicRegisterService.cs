using Organization.Api.Models;
using Organization.DataAccess;
using Organization.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Organization.Api.Services;

public class SubdivisionCharacteristicRegisterService
    : ISubdivisionCharacteristicRegisterService
{
    private readonly OrganizationDbContext _dbContext;

    public SubdivisionCharacteristicRegisterService(OrganizationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SubdivisionCharacteristicRegisterEntryDto>> GetAsync(
        DateOnly? asOfDate = null,
        int? subdivisionId = null,
        int? characteristicId = null,
        CancellationToken cancellationToken = default)
    {
        var query = DetailsQuery();

        if (subdivisionId is int subdivision)
        {
            query = query.Where(x => x.SubdivisionId == subdivision);
        }

        if (characteristicId is int characteristic)
        {
            query = query.Where(x => x.CharacteristicId == characteristic);
        }

        if (asOfDate is null)
        {
            var history = await query
                .OrderByDescending(x => x.EffectiveDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync(cancellationToken);

            return history.Select(MapToDto).ToList();
        }

        var entries = await query
            .Where(x => x.EffectiveDate <= asOfDate)
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var effectiveEntries = entries
            .GroupBy(x => new { x.SubdivisionId, x.CharacteristicId })
            .Select(group => group.First())
            .OrderBy(x => x.Subdivision.Name)
            .ThenBy(x => x.Characteristic.Name)
            .ToList();

        return effectiveEntries.Select(MapToDto).ToList();
    }

    public async Task<SubdivisionCharacteristicRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entry = await DetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entry is null ? null : MapToDto(entry);
    }

    private IQueryable<SubdivisionCharacteristicRegisterEntry> DetailsQuery()
    {
        return _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .Include(x => x.DocumentLine)
            .ThenInclude(x => x!.Document)
            .Include(x => x.Subdivision)
            .Include(x => x.Characteristic);
    }

    private static SubdivisionCharacteristicRegisterEntryDto MapToDto(
        SubdivisionCharacteristicRegisterEntry entry) => new()
    {
        Id = entry.Id,
        DocumentId = entry.DocumentLine.DocumentId,
        DocumentNumber = entry.DocumentLine.Document.DocumentNumber,
        DocumentLineId = entry.DocumentLineId,
        SubdivisionId = entry.SubdivisionId,
        SubdivisionName = entry.Subdivision.Name,
        CharacteristicId = entry.CharacteristicId,
        CharacteristicName = entry.Characteristic.Name,
        Unit = entry.Unit,
        EffectiveDate = entry.EffectiveDate,
        Value = entry.Value,
        CreatedAt = entry.CreatedAt,
        UpdatedAt = entry.UpdatedAt
    };
}
