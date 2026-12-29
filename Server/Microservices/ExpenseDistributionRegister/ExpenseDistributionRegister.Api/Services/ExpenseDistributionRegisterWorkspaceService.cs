using ExpenseDistributionRegister.Api.Models;
using ExpenseDistributionRegister.DataAccess;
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
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Некорректный период.");
        }

        var periodMonth = new DateOnly(year, month, 1);
        var entries = await _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.PeriodMonth == periodMonth)
            .OrderBy(x => x.Level)
            .ThenBy(x => x.SourceSubdivisionName)
            .ThenBy(x => x.RecipientSubdivisionName)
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
