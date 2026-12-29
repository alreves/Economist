using Economist.Messaging;
using ExpenseDistributionRegister.DataAccess;
using ExpenseDistributionRegister.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExpenseDistributionRegister.Api.Services;

public sealed class ExpenseDistributionRegisterProjectionApplier
{
    private readonly ExpenseDistributionRegisterDbContext _dbContext;

    public ExpenseDistributionRegisterProjectionApplier(
        ExpenseDistributionRegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ApplyAsync(
        ExpenseDistributionRegisterChangedEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Validate(integrationEvent);
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction = null;
        if (_dbContext.Database.IsRelational())
        {
            transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var state = await _dbContext.ProjectionStates.FindAsync(
                [integrationEvent.SourceDocumentType, integrationEvent.SourceDocumentId],
                cancellationToken);
            if (state is not null && state.LastVersion >= integrationEvent.Version)
            {
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                return;
            }

            var oldContributions = await _dbContext.Contributions
                .Where(x => x.SourceDocumentType == integrationEvent.SourceDocumentType
                    && x.SourceDocumentId == integrationEvent.SourceDocumentId)
                .ToListAsync(cancellationToken);
            var oldKeys = oldContributions.Select(ToPairKey).ToList();
            _dbContext.Contributions.RemoveRange(oldContributions);

            IReadOnlyList<ExpenseDistributionRegisterContribution> newContributions =
                integrationEvent.Deleted
                ? []
                : integrationEvent.Recipients.Select(recipient =>
                    new ExpenseDistributionRegisterContribution
                    {
                        SourceDocumentType = integrationEvent.SourceDocumentType,
                        SourceDocumentId = integrationEvent.SourceDocumentId,
                        PeriodMonth = integrationEvent.PeriodMonth,
                        SourceSubdivisionId = integrationEvent.SourceSubdivisionId,
                        SourceSubdivisionName = integrationEvent.SourceSubdivisionName,
                        RecipientSubdivisionId = recipient.RecipientSubdivisionId,
                        RecipientSubdivisionName = recipient.RecipientSubdivisionName
                    }).ToList();
            _dbContext.Contributions.AddRange(newContributions);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var newByKey = newContributions.ToDictionary(ToPairKey);
            var affectedKeys = oldKeys
                .Concat(newByKey.Keys)
                .Distinct()
                .ToList();
            var affectedPeriods = affectedKeys
                .Select(x => x.PeriodMonth)
                .Distinct()
                .ToList();
            foreach (var key in affectedKeys)
            {
                var remaining = await _dbContext.Contributions
                    .AsNoTracking()
                    .Where(x => x.PeriodMonth == key.PeriodMonth
                        && x.SourceSubdivisionId == key.SourceSubdivisionId
                        && x.RecipientSubdivisionId == key.RecipientSubdivisionId)
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                var entry = await _dbContext.Entries.FirstOrDefaultAsync(
                    x => x.PeriodMonth == key.PeriodMonth
                        && x.SourceSubdivisionId == key.SourceSubdivisionId
                        && x.RecipientSubdivisionId == key.RecipientSubdivisionId,
                    cancellationToken);

                if (remaining is null)
                {
                    if (entry is not null)
                    {
                        _dbContext.Entries.Remove(entry);
                    }

                    continue;
                }

                if (entry is null)
                {
                    entry = new ExpenseDistributionRegisterEntry
                    {
                        PeriodMonth = key.PeriodMonth,
                        SourceSubdivisionId = key.SourceSubdivisionId,
                        RecipientSubdivisionId = key.RecipientSubdivisionId
                    };
                    _dbContext.Entries.Add(entry);
                }

                var preferred = newByKey.GetValueOrDefault(key) ?? remaining;
                entry.SourceSubdivisionName = preferred.SourceSubdivisionName;
                entry.RecipientSubdivisionName = preferred.RecipientSubdivisionName;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await RecomputeLevelsAsync(affectedPeriods, cancellationToken);

            var now = DateTime.UtcNow;
            if (state is null)
            {
                state = new ExpenseDistributionRegisterProjectionState
                {
                    SourceDocumentType = integrationEvent.SourceDocumentType,
                    SourceDocumentId = integrationEvent.SourceDocumentId
                };
                _dbContext.ProjectionStates.Add(state);
            }

            state.SourceDocumentNumber = integrationEvent.SourceDocumentNumber;
            state.LastVersion = integrationEvent.Version;
            state.LastEventId = integrationEvent.EventId;
            state.UpdatedAt = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task RecomputeLevelsAsync(
        IReadOnlyCollection<DateOnly> periods,
        CancellationToken cancellationToken)
    {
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
    }

    private static void Validate(ExpenseDistributionRegisterChangedEvent integrationEvent)
    {
        if (string.IsNullOrWhiteSpace(integrationEvent.SourceDocumentType)
            || integrationEvent.SourceDocumentId == 0
            || string.IsNullOrWhiteSpace(integrationEvent.SourceDocumentNumber)
            || integrationEvent.Version <= 0
            || integrationEvent.SourceSubdivisionId <= 0
            || string.IsNullOrWhiteSpace(integrationEvent.SourceSubdivisionName))
        {
            throw new InvalidDataException(
                "Expense distribution register integration event is invalid.");
        }

        if (integrationEvent.Deleted)
        {
            return;
        }

        if (integrationEvent.Recipients is null || integrationEvent.Recipients.Count == 0)
        {
            throw new InvalidDataException(
                "Expense distribution register event has no recipients.");
        }

        var recipientIds = new HashSet<int>();
        foreach (var recipient in integrationEvent.Recipients)
        {
            if (recipient.RecipientSubdivisionId <= 0
                || string.IsNullOrWhiteSpace(recipient.RecipientSubdivisionName)
                || !recipientIds.Add(recipient.RecipientSubdivisionId))
            {
                throw new InvalidDataException(
                    "Expense distribution register event contains an invalid recipient.");
            }
        }
    }

    private static PairKey ToPairKey(
        ExpenseDistributionRegisterContribution contribution) =>
        new(
            contribution.PeriodMonth,
            contribution.SourceSubdivisionId,
            contribution.RecipientSubdivisionId);

    private readonly record struct PairKey(
        DateOnly PeriodMonth,
        int SourceSubdivisionId,
        int RecipientSubdivisionId);
}
