using ActualServiceQuantitiesRegister.Api.Models;
using ActualServiceQuantitiesRegister.DataAccess;
using Economist.Documents;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantitiesRegister.Api.Services;

public sealed class ActualServiceQuantitiesRegisterWorkspaceService
{
    private readonly ActualServiceQuantitiesRegisterDbContext _dbContext;

    public ActualServiceQuantitiesRegisterWorkspaceService(
        ActualServiceQuantitiesRegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ActualServiceQuantitiesRegisterWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Некорректный период.");
        }

        if (!Enum.IsDefined(sortBy) || !Enum.IsDefined(sortDirection))
        {
            throw new ArgumentException(
                "Параметры сортировки регистра указаны неверно.",
                nameof(sortBy));
        }

        var periodMonth = new DateOnly(year, month, 1);
        var query = _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.PeriodMonth == periodMonth);
        var ordered = sortBy switch
        {
            RegisterListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.PeriodMonth)
                : query.OrderByDescending(x => x.PeriodMonth),
            RegisterListSortField.Subdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.SourceSubdivisionName)
                : query.OrderByDescending(x => x.SourceSubdivisionName),
            RegisterListSortField.SourceSubdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.SourceSubdivisionName)
                : query.OrderByDescending(x => x.SourceSubdivisionName),
            RegisterListSortField.RecipientSubdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.RecipientSubdivisionName)
                : query.OrderByDescending(x => x.RecipientSubdivisionName),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var entries = await (sortDirection == DocumentSortDirection.Ascending
                ? ordered.ThenBy(x => x.Id)
                : ordered.ThenByDescending(x => x.Id))
            .Select(x => new ActualServiceQuantitiesRegisterEntryDto
            {
                Id = x.Id,
                SourceDocumentId = x.SourceDocumentId.ToString(),
                SourceDocumentNumber = x.SourceDocumentNumber,
                PeriodMonth = x.PeriodMonth,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                ProvidedServiceId = x.ProvidedServiceId,
                ProvidedServiceName = x.ProvidedServiceName,
                RecipientSubdivisionId = x.RecipientSubdivisionId,
                RecipientSubdivisionName = x.RecipientSubdivisionName,
                Quantity = x.Quantity
            })
            .ToListAsync(cancellationToken);
        return new ActualServiceQuantitiesRegisterWorkspaceDto
        {
            Entries = entries
        };
    }
}
