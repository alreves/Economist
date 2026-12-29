using ActualServiceQuantities.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Register;

public sealed class ActualServiceQuantityRegisterBackfillService
{
    private const int BatchSize = 200;
    private readonly ActualServiceQuantitiesDbContext _dbContext;

    public ActualServiceQuantityRegisterBackfillService(
        ActualServiceQuantitiesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> BackfillAsync(CancellationToken cancellationToken = default)
    {
        var inserted = 0;
        ulong? lastId = null;

        while (true)
        {
            var query = _dbContext.ActualServiceQuantityDocuments
                .AsNoTracking()
                .Include(x => x.Lines)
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
                .Select(x => ActualServiceQuantityRegisterOutboxFactory.GetMessageKey(x.Id))
                .ToList();
            var existingKeys = (await _dbContext.OutboxMessages
                    .AsNoTracking()
                    .Where(x => keys.Contains(x.MessageKey))
                    .Select(x => x.MessageKey)
                    .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.Ordinal);

            foreach (var document in documents)
            {
                var key = ActualServiceQuantityRegisterOutboxFactory.GetMessageKey(
                    document.Id);
                if (existingKeys.Contains(key))
                {
                    continue;
                }

                _dbContext.OutboxMessages.Add(
                    ActualServiceQuantityRegisterOutboxFactory.CreateForBackfill(document));
                inserted += 1;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            lastId = documents[^1].Id;
        }

        return inserted;
    }
}
