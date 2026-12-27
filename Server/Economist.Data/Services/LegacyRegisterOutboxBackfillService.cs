using Economist.Data.Register;
using Economist.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Services;

public sealed class LegacyRegisterOutboxBackfillService
{
    private const int BatchSize = 200;
    private readonly EconomistDbContext _dbContext;

    public LegacyRegisterOutboxBackfillService(EconomistDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> BackfillAsync(CancellationToken cancellationToken = default)
    {
        return await BackfillInputsAsync(cancellationToken)
            + await BackfillConditionallyFixedExpensesAsync(cancellationToken);
    }

    private async Task<int> BackfillInputsAsync(CancellationToken cancellationToken)
    {
        var inserted = 0;
        ulong? lastId = null;

        while (true)
        {
            var query = _dbContext.IncomeExpensesInputs
                .AsNoTracking()
                .Include(x => x.Lines)
                .ThenInclude(x => x.Article)
                .AsQueryable();
            if (lastId is ulong id)
            {
                query = query.Where(x => x.Id > id);
            }

            var documents = await query
                .OrderBy(x => x.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);
            if (documents.Count == 0)
            {
                break;
            }

            var keys = documents
                .Select(RegisterDocumentOutboxFactory.GetMessageKey)
                .ToList();
            var existingKeys = (await _dbContext.OutboxMessages
                    .AsNoTracking()
                    .Where(x => keys.Contains(x.MessageKey))
                    .Select(x => x.MessageKey)
                    .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.Ordinal);

            foreach (var document in documents)
            {
                var key = RegisterDocumentOutboxFactory.GetMessageKey(document);
                if (existingKeys.Contains(key))
                {
                    continue;
                }

                _dbContext.OutboxMessages.Add(
                    RegisterDocumentOutboxFactory.CreateForBackfill(document));
                inserted += 1;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            lastId = documents[^1].Id;
        }

        return inserted;
    }

    private async Task<int> BackfillConditionallyFixedExpensesAsync(
        CancellationToken cancellationToken)
    {
        var inserted = 0;
        ulong? lastId = null;

        while (true)
        {
            var query = _dbContext.ConditionallyFixedExpenseDocuments
                .AsNoTracking()
                .Include(x => x.Article)
                .Include(x => x.Allocations)
                .AsQueryable();
            if (lastId is ulong id)
            {
                query = query.Where(x => x.Id > id);
            }

            var documents = await query
                .OrderBy(x => x.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);
            if (documents.Count == 0)
            {
                break;
            }

            var keys = documents
                .Select(RegisterDocumentOutboxFactory.GetMessageKey)
                .ToList();
            var existingKeys = (await _dbContext.OutboxMessages
                    .AsNoTracking()
                    .Where(x => keys.Contains(x.MessageKey))
                    .Select(x => x.MessageKey)
                    .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.Ordinal);

            foreach (var document in documents)
            {
                var key = RegisterDocumentOutboxFactory.GetMessageKey(document);
                if (existingKeys.Contains(key))
                {
                    continue;
                }

                _dbContext.OutboxMessages.Add(
                    RegisterDocumentOutboxFactory.CreateForBackfill(document));
                inserted += 1;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            lastId = documents[^1].Id;
        }

        return inserted;
    }
}
