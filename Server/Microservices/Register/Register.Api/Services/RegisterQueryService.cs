using Economist.Documents;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using Register.Api.Models;
using Register.DataAccess;
using Register.DataAccess.Entities;

namespace Register.Api.Services;

public class RegisterQueryService
{
    private readonly RegisterDbContext _dbContext;

    public RegisterQueryService(RegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<RegisterEntryDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        return (await GetPageByDateRangeAsync(
            start,
            start.AddMonths(1),
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<IReadOnlyList<RegisterEntryDto>> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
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

        var start = from;
        var end = to.AddDays(1);
        return (await GetPageByDateRangeAsync(
            start,
            end,
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<PagedResult<RegisterEntryDto>> GetPageByMonthAsync(
        int year,
        int month,
        int? subdivisionId,
        RegisterListSortField sortBy = RegisterListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        var start = new DateOnly(year, month, 1);
        return await GetPageByDateRangeAsync(
            start,
            start.AddMonths(1),
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    public async Task<PagedResult<RegisterEntryDto>> GetPageByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId,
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

        return await GetPageByDateRangeAsync(
            from,
            to.AddDays(1),
            subdivisionId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    public async Task<RegisterSummaryDto> GetSummaryAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw new ArgumentException(
                "Дата окончания периода не может быть раньше даты начала.",
                nameof(to));
        }

        var query = BuildQuery(from, to.AddDays(1), subdivisionId);
        var income = await query
            .Where(x => x.TypeId == 1)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        var expense = await query
            .Where(x => x.TypeId == 2)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;
        return new RegisterSummaryDto
        {
            IncomeAmount = income,
            ExpenseAmount = expense,
            Balance = income - expense
        };
    }

    private async Task<PagedResult<RegisterEntryDto>> GetPageByDateRangeAsync(
        DateOnly start,
        DateOnly end,
        int? subdivisionId,
        RegisterListSortField sortBy,
        DocumentSortDirection sortDirection,
        CancellationToken cancellationToken,
        int? page = null,
        int? pageSize = null)
    {
        if (!Enum.IsDefined(sortBy)
            || !Enum.IsDefined(sortDirection)
            || sortBy == RegisterListSortField.RecipientSubdivision)
        {
            throw new ArgumentException(
                "Параметры сортировки регистра указаны неверно.",
                nameof(sortBy));
        }

        var query = BuildQuery(start, end, subdivisionId);

        var ordered = sortBy switch
        {
            RegisterListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.OperationDate)
                : query.OrderByDescending(x => x.OperationDate),
            RegisterListSortField.Subdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.SubdivisionName)
                : query.OrderByDescending(x => x.SubdivisionName),
            RegisterListSortField.SourceSubdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.SourceSubdivisionName)
                : query.OrderByDescending(x => x.SourceSubdivisionName),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
                ? ordered.ThenBy(x => x.Id)
                : ordered.ThenByDescending(x => x.Id);
        var pageRequest = PageRequest.From(page, pageSize);
        var totalCount = pageRequest.IsPaged
            ? await orderedWithTieBreaker.LongCountAsync(cancellationToken)
            : 0;
        var entries = await pageRequest.Apply(orderedWithTieBreaker)
            .ToListAsync(cancellationToken);
        if (!pageRequest.IsPaged) totalCount = entries.Count;
        return new PagedResult<RegisterEntryDto>
        {
            Items = entries.Select(MapToDto).ToList(),
            Pagination = pageRequest.ToPageInfo(totalCount)
        };
    }

    private IQueryable<RegisterProjectionEntry> BuildQuery(
        DateOnly start,
        DateOnly end,
        int? subdivisionId)
    {
        var query = _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.OperationDate >= start && x.OperationDate < end);
        return subdivisionId is int subdivision
            ? query.Where(x => x.SubdivisionId == subdivision)
            : query;
    }

    public async Task<RegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var entry = await _dbContext.Entries
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entry is null ? null : MapToDto(entry);
    }

    public async Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default)
    {
        var latest = await _dbContext.Entries
            .AsNoTracking()
            .OrderByDescending(x => x.OperationDate)
            .Select(x => x.OperationDate)
            .FirstOrDefaultAsync(cancellationToken);
        return latest == default
            ? null
            : new DateOnly(latest.Year, latest.Month, 1);
    }

    private static RegisterEntryDto MapToDto(RegisterProjectionEntry entry)
    {
        var documentType = ParseDocumentType(entry.SourceDocumentType);
        var isInput = documentType == DocumentType.IncomeExpensesInput;
        return new RegisterEntryDto
        {
            Id = entry.Id,
            DocumentType = (int)documentType,
            DocumentTypeName = GetDocumentTypeName(documentType, entry.TypeId),
            DocumentId = entry.SourceDocumentId.ToString(),
            DocumentNumber = entry.SourceDocumentNumber,
            InputId = isInput ? entry.SourceDocumentId.ToString() : null,
            ConditionallyFixedExpenseDocumentId =
                documentType == DocumentType.ConditionallyFixedExpense
                    ? entry.SourceDocumentId.ToString()
                    : null,
            SubdivisionId = entry.SubdivisionId,
            SubdivisionName = entry.SubdivisionName,
            SourceSubdivisionId = entry.SourceSubdivisionId,
            SourceSubdivisionName = entry.SourceSubdivisionName,
            ArticleId = entry.ArticleId,
            ArticleName = entry.ArticleName,
            TypeId = entry.TypeId,
            IncomeExpenseKindId = entry.IncomeExpenseKindId,
            IncomeExpenseKindName = GetIncomeExpenseKindName(entry.IncomeExpenseKindId),
            OperationDate = entry.OperationDate,
            Amount = entry.Amount,
            CreatedAt = entry.CreatedAt,
            UpdatedAt = entry.UpdatedAt
        };
    }

    private static DocumentType ParseDocumentType(string value) =>
        Enum.TryParse<DocumentType>(value, ignoreCase: false, out var documentType)
            && Enum.IsDefined(documentType)
                ? documentType
                : throw new InvalidDataException(
                    $"Unknown register source document type '{value}'.");

    private static string GetDocumentTypeName(
        DocumentType documentType,
        int lineTypeId) => documentType switch
        {
            DocumentType.IncomeExpensesInput =>
                lineTypeId == 1 ? "Ввод дохода" : "Ввод расхода",
            DocumentType.ConditionallyFixedExpense =>
                "Условно-постоянный расход",
            DocumentType.ServiceCostCalculationDocument =>
                "Расчёт стоимости услуг",
            _ => documentType.ToString()
        };

    private static string GetIncomeExpenseKindName(int incomeExpenseKindId) =>
        incomeExpenseKindId switch
        {
            (int)IncomeExpenseKind.Own => "Собственные",
            (int)IncomeExpenseKind.Indirect => "Косвенные",
            _ => incomeExpenseKindId.ToString()
        };
}
