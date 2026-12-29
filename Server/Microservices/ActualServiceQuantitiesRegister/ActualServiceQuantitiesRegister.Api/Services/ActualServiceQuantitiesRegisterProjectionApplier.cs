using ActualServiceQuantitiesRegister.DataAccess;
using ActualServiceQuantitiesRegister.DataAccess.Entities;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantitiesRegister.Api.Services;

public sealed class ActualServiceQuantitiesRegisterProjectionApplier
{
    private readonly ActualServiceQuantitiesRegisterDbContext _dbContext;

    public ActualServiceQuantitiesRegisterProjectionApplier(
        ActualServiceQuantitiesRegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ApplyAsync(
        ActualServiceQuantityRegisterChangedEvent integrationEvent,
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
                [integrationEvent.DocumentId],
                cancellationToken);
            if (state is not null && state.LastVersion >= integrationEvent.Version)
            {
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                return;
            }

            var existingEntries = await _dbContext.Entries
                .Where(x => x.SourceDocumentId == integrationEvent.DocumentId)
                .ToListAsync(cancellationToken);
            _dbContext.Entries.RemoveRange(existingEntries);

            var now = DateTime.UtcNow;
            if (!integrationEvent.Deleted)
            {
                _dbContext.Entries.AddRange(integrationEvent.Lines.Select(line =>
                    new ActualServiceQuantityRegisterEntry
                    {
                        SourceDocumentId = integrationEvent.DocumentId,
                        SourceDocumentNumber = integrationEvent.DocumentNumber,
                        PeriodMonth = integrationEvent.PeriodMonth,
                        SourceSubdivisionId = integrationEvent.SourceSubdivisionId,
                        SourceSubdivisionName = integrationEvent.SourceSubdivisionName,
                        ProvidedServiceId = integrationEvent.ProvidedServiceId,
                        ProvidedServiceName = integrationEvent.ProvidedServiceName,
                        RecipientSubdivisionId = line.RecipientSubdivisionId,
                        RecipientSubdivisionName = line.RecipientSubdivisionName,
                        Quantity = line.Quantity,
                        CreatedAt = now
                    }));
            }

            if (state is null)
            {
                state = new ActualServiceQuantityRegisterProjectionState
                {
                    SourceDocumentId = integrationEvent.DocumentId
                };
                _dbContext.ProjectionStates.Add(state);
            }

            state.SourceDocumentNumber = integrationEvent.DocumentNumber;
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

    private static void Validate(ActualServiceQuantityRegisterChangedEvent integrationEvent)
    {
        if (integrationEvent.DocumentId == 0
            || integrationEvent.Version <= 0
            || string.IsNullOrWhiteSpace(integrationEvent.DocumentNumber)
            || string.IsNullOrWhiteSpace(integrationEvent.SourceSubdivisionName)
            || integrationEvent.SourceSubdivisionId <= 0
            || string.IsNullOrWhiteSpace(integrationEvent.ProvidedServiceName)
            || integrationEvent.ProvidedServiceId <= 0)
        {
            throw new InvalidDataException(
                "Actual service quantity register integration event is invalid.");
        }

        if (integrationEvent.Deleted)
        {
            return;
        }

        if (integrationEvent.Lines is null || integrationEvent.Lines.Count == 0)
        {
            throw new InvalidDataException(
                "Actual service quantity register event has no recipient lines.");
        }

        var recipientIds = new HashSet<int>();
        foreach (var line in integrationEvent.Lines)
        {
            if (line.RecipientSubdivisionId <= 0
                || string.IsNullOrWhiteSpace(line.RecipientSubdivisionName)
                || line.Quantity <= 0
                || !recipientIds.Add(line.RecipientSubdivisionId))
            {
                throw new InvalidDataException(
                    "Actual service quantity register event contains an invalid line.");
            }
        }
    }
}
