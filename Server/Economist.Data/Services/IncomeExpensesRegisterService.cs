using Economist.Data.Models;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Services;

public class IncomeExpensesRegisterService : IIncomeExpensesRegisterService
{
    private readonly EconomistDbContext _dbContext;

    public IncomeExpensesRegisterService(EconomistDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<IncomeExpensesRegisterEntryDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default)
    {
        ValidateMonth(year, month);
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);

        var query = DetailsQuery()
            .Where(x => x.OperationDate >= start && x.OperationDate < end);

        if (subdivisionId is int id)
        {
            query = query.Where(x => x.SubdivisionId == id);
        }

        var entries = await query
            .OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return entries.Select(MapToDto).ToList();
    }

    public async Task<IncomeExpensesRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entry = await DetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entry is null ? null : MapToDto(entry);
    }

    private IQueryable<IncomeExpensesRegisterEntry> DetailsQuery()
    {
        return _dbContext.IncomeExpensesRegisterEntries
            .AsNoTracking()
            .Include(x => x.InputLine)
            .ThenInclude(x => x!.Input)
            .Include(x => x.ConditionallyFixedExpenseAllocation)
            .ThenInclude(x => x!.Document)
            .Include(x => x.Subdivision)
            .Include(x => x.Article);
    }

    private static void ValidateMonth(int year, int month)
    {
        if (year is < 2000 or > 2100)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "Год должен быть в диапазоне от 2000 до 2100.");
        }

        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month), "Месяц должен быть в диапазоне от 1 до 12.");
        }
    }

    private static IncomeExpensesRegisterEntryDto MapToDto(IncomeExpensesRegisterEntry entry) => new()
    {
        Id = entry.Id,
        DocumentType = entry.DocumentType,
        DocumentId = entry.InputLine?.InputId
            ?? entry.ConditionallyFixedExpenseAllocation?.DocumentId
            ?? 0,
        DocumentNumber = entry.InputLine?.Input.DocumentNumber
            ?? entry.ConditionallyFixedExpenseAllocation?.Document.DocumentNumber
            ?? string.Empty,
        InputId = entry.InputLine?.InputId,
        InputLineId = entry.InputLineId,
        ConditionallyFixedExpenseDocumentId =
            entry.ConditionallyFixedExpenseAllocation?.DocumentId,
        SubdivisionId = entry.SubdivisionId,
        SubdivisionName = entry.Subdivision.Name,
        ArticleId = entry.ArticleId,
        ArticleName = entry.Article.Name,
        TypeId = entry.TypeId,
        OperationDate = entry.OperationDate,
        Amount = entry.Amount,
        CreatedAt = entry.CreatedAt,
        UpdatedAt = entry.UpdatedAt
    };
}
