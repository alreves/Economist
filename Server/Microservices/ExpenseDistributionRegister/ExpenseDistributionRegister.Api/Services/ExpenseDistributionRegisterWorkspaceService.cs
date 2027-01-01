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
        int? year,
        int? month,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if ((year.HasValue && year.Value is < 2000 or > 2100)
            || (month.HasValue && month.Value is < 1 or > 12))
        {
            throw new ArgumentException("Некорректный период.");
        }

        var periodMonth = year.HasValue && month.HasValue
            ? new DateOnly(year.Value, month.Value, 1)
            : await _dbContext.Entries
                .AsNoTracking()
                .OrderByDescending(x => x.PeriodMonth)
                .Select(x => (DateOnly?)x.PeriodMonth)
                .FirstOrDefaultAsync(cancellationToken)
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var result = await GetByPeriodCoreAsync(
            periodMonth,
            periodMonth,
            sortBy,
            sortDirection,
            cancellationToken);
        result.PeriodTo = periodMonth.AddMonths(1).AddDays(-1);
        return result;
    }

    public async Task<ExpenseDistributionRegisterWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw new ArgumentException(
                "Дата окончания периода не может быть раньше даты начала.",
                nameof(to));
        }

        var queryFrom = new DateOnly(from.Year, from.Month, 1);
        var queryTo = new DateOnly(to.Year, to.Month, 1);
        var result = await GetByPeriodCoreAsync(
            queryFrom,
            queryTo,
            sortBy,
            sortDirection,
            cancellationToken);
        result.Year = from.Year;
        result.Month = from.Month;
        result.PeriodFrom = from;
        result.PeriodTo = to;
        return result;
    }

    private async Task<ExpenseDistributionRegisterWorkspaceDto> GetByPeriodCoreAsync(
        DateOnly periodFrom,
        DateOnly periodTo,
        RegisterListSortField sortBy,
        DocumentSortDirection sortDirection,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(sortBy) || !Enum.IsDefined(sortDirection))
        {
            throw new ArgumentException(
                "Параметры сортировки регистра указаны неверно.",
                nameof(sortBy));
        }

        var query = _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.PeriodMonth >= periodFrom && x.PeriodMonth <= periodTo);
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
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Entries = entries
        };
    }
}
