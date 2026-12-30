using ExpenseDistributionRegister.Api.Models;
using ExpenseDistributionRegister.DataAccess;
using Economist.Documents;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDistributionRegister.Api.Services;

public sealed class ExpenseDistributionRegisterWorkspaceService
{
    private readonly ExpenseDistributionRegisterDbContext _dbContext;

    public ExpenseDistributionRegisterWorkspaceService(
        ExpenseDistributionRegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ExpenseDistributionRegisterWorkspaceDto> GetByMonthAsync(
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
            .Select(x => new ExpenseDistributionRegisterEntryDto
            {
                Id = x.Id,
                PeriodMonth = x.PeriodMonth,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                RecipientSubdivisionId = x.RecipientSubdivisionId,
                RecipientSubdivisionName = x.RecipientSubdivisionName,
                Level = x.Level
            })
            .ToListAsync(cancellationToken);
        return new ExpenseDistributionRegisterWorkspaceDto
        {
            Entries = entries
        };
    }
}
