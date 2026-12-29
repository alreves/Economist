using ExpenseDistributionRegister.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDistributionRegister.Api.Services;

public sealed class ExpenseDistributionRegisterLevelBackfillService
{
    private readonly ExpenseDistributionRegisterDbContext _dbContext;

    public ExpenseDistributionRegisterLevelBackfillService(
        ExpenseDistributionRegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task BackfillAsync(CancellationToken cancellationToken = default)
    {
        var periods = await _dbContext.Entries
            .AsNoTracking()
            .Select(x => x.PeriodMonth)
            .Distinct()
            .ToListAsync(cancellationToken);
        foreach (var period in periods)
        {
            var entries = await _dbContext.Entries
                .Where(x => x.PeriodMonth == period)
                .ToListAsync(cancellationToken);
            var levels = ExpenseDistributionRegisterLevelCalculator.Calculate(entries);
            foreach (var entry in entries)
            {
                entry.Level = levels is not null
                    && levels.TryGetValue(entry.RecipientSubdivisionId, out var level)
                        ? level
                        : null;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
