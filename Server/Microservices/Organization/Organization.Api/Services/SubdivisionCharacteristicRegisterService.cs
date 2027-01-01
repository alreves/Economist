using Economist.Documents;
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
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        if (!Enum.IsDefined(sortBy)
            || !Enum.IsDefined(sortDirection)
            || sortBy is RegisterListSortField.SourceSubdivision
                or RegisterListSortField.RecipientSubdivision)
        {
            throw new ArgumentException(
                "Параметры сортировки регистра указаны неверно.",
                nameof(sortBy));
        }

        var query = DetailsQuery();

        if (subdivisionId is int subdivision)
        {
            query = query.Where(x => x.SubdivisionId == subdivision);
        }

        if (characteristicId is int characteristic)
        {
            query = query.Where(x => x.CharacteristicId == characteristic);
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
        {
            throw new ArgumentException(
                "Дата окончания периода не может быть раньше даты начала.",
                nameof(toDate));
        }

        if (fromDate.HasValue)
        {
            query = query.Where(x => x.EffectiveDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(x => x.EffectiveDate <= toDate.Value);
        }

        if (asOfDate is null)
        {
            var orderedQuery = OrderQuery(query, sortBy, sortDirection);
            var history = await (sortDirection == DocumentSortDirection.Ascending
                    ? orderedQuery.ThenBy(x => x.Id)
                    : orderedQuery.ThenByDescending(x => x.Id))
                .ToListAsync(cancellationToken);

            return history.Select(MapToDto).ToList();
        }

        var entries = await query
            .Where(x => x.EffectiveDate <= asOfDate)
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var effectiveEntries = OrderEntries(entries
            .GroupBy(x => new { x.SubdivisionId, x.CharacteristicId })
            .Select(group => group.First())
            .ToList(), sortBy, sortDirection);

        return effectiveEntries.Select(MapToDto).ToList();
    }

    private static IOrderedQueryable<SubdivisionCharacteristicRegisterEntry> OrderQuery(
        IQueryable<SubdivisionCharacteristicRegisterEntry> query,
        RegisterListSortField sortBy,
        DocumentSortDirection sortDirection) =>
        sortBy switch
        {
            RegisterListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.EffectiveDate)
                : query.OrderByDescending(x => x.EffectiveDate),
            RegisterListSortField.Subdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.Subdivision.Name)
                : query.OrderByDescending(x => x.Subdivision.Name),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };

    private static List<SubdivisionCharacteristicRegisterEntry> OrderEntries(
        List<SubdivisionCharacteristicRegisterEntry> entries,
        RegisterListSortField sortBy,
        DocumentSortDirection sortDirection)
    {
        var ordered = sortBy switch
        {
            RegisterListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? entries.OrderBy(x => x.EffectiveDate)
                : entries.OrderByDescending(x => x.EffectiveDate),
            RegisterListSortField.Subdivision => sortDirection == DocumentSortDirection.Ascending
                ? entries.OrderBy(x => x.Subdivision.Name)
                : entries.OrderByDescending(x => x.Subdivision.Name),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        return (sortDirection == DocumentSortDirection.Ascending
                ? ordered.ThenBy(x => x.Id)
                : ordered.ThenByDescending(x => x.Id))
            .ToList();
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
