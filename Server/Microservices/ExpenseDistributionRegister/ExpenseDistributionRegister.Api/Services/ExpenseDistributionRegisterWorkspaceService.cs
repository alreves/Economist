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
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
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
            cancellationToken,
            page,
            pageSize);
        result.PeriodTo = periodMonth.AddMonths(1).AddDays(-1);
        return result;
    }

    public async Task<ExpenseDistributionRegisterWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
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
            cancellationToken,
            page,
            pageSize);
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
        CancellationToken cancellationToken,
        int? page = null,
        int? pageSize = null)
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
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
                ? ordered.ThenBy(x => x.Id)
                : ordered.ThenByDescending(x => x.Id);
        var pageRequest = PageRequest.From(page, pageSize);
        var projected = orderedWithTieBreaker
            .Select(x => new ExpenseDistributionRegisterEntryDto
            {
                Id = x.Id,
                PeriodMonth = x.PeriodMonth,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                RecipientSubdivisionId = x.RecipientSubdivisionId,
                RecipientSubdivisionName = x.RecipientSubdivisionName,
                Level = x.Level
            });
        var totalCount = pageRequest.IsPaged
            ? await projected.LongCountAsync(cancellationToken)
            : 0;
        var entries = await pageRequest.Apply(projected).ToListAsync(cancellationToken);
        if (!pageRequest.IsPaged) totalCount = entries.Count;
        var sourceDocumentsByEntry = await GetSourceDocumentsAsync(
            periodFrom,
            periodTo,
            entries,
            cancellationToken);
        foreach (var entry in entries)
        {
            if (sourceDocumentsByEntry.TryGetValue(
                    new EntryKey(
                        entry.PeriodMonth,
                        entry.SourceSubdivisionId,
                        entry.RecipientSubdivisionId),
                    out var sourceDocuments))
            {
                entry.SourceDocuments = sourceDocuments;
            }
        }

        return new ExpenseDistributionRegisterWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = pageRequest.ToPageInfo(totalCount),
            Entries = entries
        };
    }

    private async Task<IReadOnlyDictionary<EntryKey, IReadOnlyList<ExpenseDistributionRegisterSourceDocumentDto>>>
        GetSourceDocumentsAsync(
            DateOnly periodFrom,
            DateOnly periodTo,
            IReadOnlyCollection<ExpenseDistributionRegisterEntryDto> entries,
            CancellationToken cancellationToken)
    {
        if (entries.Count == 0)
        {
            return new Dictionary<EntryKey, IReadOnlyList<ExpenseDistributionRegisterSourceDocumentDto>>();
        }

        var sourceIds = entries.Select(x => x.SourceSubdivisionId).Distinct().ToList();
        var recipientIds = entries.Select(x => x.RecipientSubdivisionId).Distinct().ToList();
        var rows = await (
                from contribution in _dbContext.Contributions.AsNoTracking()
                join state in _dbContext.ProjectionStates.AsNoTracking()
                    on new
                    {
                        contribution.SourceDocumentType,
                        contribution.SourceDocumentId
                    }
                    equals new
                    {
                        state.SourceDocumentType,
                        state.SourceDocumentId
                    }
                where contribution.PeriodMonth >= periodFrom
                    && contribution.PeriodMonth <= periodTo
                    && sourceIds.Contains(contribution.SourceSubdivisionId)
                    && recipientIds.Contains(contribution.RecipientSubdivisionId)
                select new
                {
                    contribution.PeriodMonth,
                    contribution.SourceSubdivisionId,
                    contribution.RecipientSubdivisionId,
                    state.SourceDocumentType,
                    state.SourceDocumentId,
                    state.SourceDocumentNumber
                })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => new EntryKey(
                x.PeriodMonth,
                x.SourceSubdivisionId,
                x.RecipientSubdivisionId))
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<ExpenseDistributionRegisterSourceDocumentDto>)group
                    .GroupBy(x => new
                    {
                        x.SourceDocumentType,
                        x.SourceDocumentId
                    })
                    .Select(documentGroup => documentGroup.First())
                    .OrderBy(x => x.SourceDocumentNumber, StringComparer.Ordinal)
                    .Select(x => new ExpenseDistributionRegisterSourceDocumentDto
                    {
                        SourceDocumentType = x.SourceDocumentType,
                        SourceDocumentTypeName = GetSourceDocumentTypeName(
                            x.SourceDocumentType),
                        SourceDocumentNumber = x.SourceDocumentNumber
                    })
                    .ToList());
    }

    private static string GetSourceDocumentTypeName(string sourceDocumentType) =>
        sourceDocumentType switch
        {
            nameof(DocumentType.SubdivisionServiceProvisionDocument) =>
                "Оказание услуг подразделениям",
            nameof(DocumentType.ActualServiceQuantityDocument) =>
                "Фактическое количество оказанных услуг",
            _ => sourceDocumentType
        };

    private readonly record struct EntryKey(
        DateOnly PeriodMonth,
        int SourceSubdivisionId,
        int RecipientSubdivisionId);
}
