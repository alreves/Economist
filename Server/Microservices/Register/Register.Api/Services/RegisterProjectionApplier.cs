using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using Register.DataAccess;
using Register.DataAccess.Entities;

namespace Register.Api.Services;

public sealed class RegisterProjectionApplier
{
    private readonly RegisterDbContext _dbContext;

    public RegisterProjectionApplier(RegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ApplyAsync(
        RegisterDocumentChangedEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(integrationEvent.DocumentType)
            || integrationEvent.DocumentId == 0
            || integrationEvent.Version <= 0)
        {
            throw new InvalidDataException("Register integration event is invalid.");
        }

        if (integrationEvent.Lines.Any(line =>
                !Enum.IsDefined((IncomeExpenseKind)line.IncomeExpenseKindId)))
        {
            throw new InvalidDataException(
                "Register integration event contains an unknown income/expense kind.");
        }

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction = null;
        if (_dbContext.Database.IsRelational())
        {
            transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var state = await _dbContext.ProjectionStates.FindAsync(
                [integrationEvent.DocumentType, integrationEvent.DocumentId],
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
                .Where(x => x.SourceDocumentType == integrationEvent.DocumentType
                    && x.SourceDocumentId == integrationEvent.DocumentId)
                .ToListAsync(cancellationToken);
            _dbContext.Entries.RemoveRange(existingEntries);

            var now = DateTime.UtcNow;
            if (!integrationEvent.Deleted)
            {
                _dbContext.Entries.AddRange(integrationEvent.Lines.Select(line =>
                    new RegisterProjectionEntry
                    {
                        SourceDocumentType = integrationEvent.DocumentType,
                        SourceDocumentId = integrationEvent.DocumentId,
                        SourceDocumentNumber = integrationEvent.DocumentNumber,
                        SubdivisionId = line.SubdivisionId,
                        SubdivisionName = line.SubdivisionName,
                        SourceSubdivisionId = line.SourceSubdivisionId > 0
                            ? line.SourceSubdivisionId
                            : line.SubdivisionId,
                        SourceSubdivisionName = string.IsNullOrWhiteSpace(
                            line.SourceSubdivisionName)
                                ? line.SubdivisionName
                                : line.SourceSubdivisionName,
                        ArticleId = line.ArticleId,
                        ArticleName = line.ArticleName,
                        TypeId = line.TypeId,
                        IncomeExpenseKindId = line.IncomeExpenseKindId,
                        OperationDate = integrationEvent.OperationDate,
                        Amount = line.Amount,
                        CreatedAt = now
                    }));
            }

            if (state is null)
            {
                state = new RegisterProjectionState
                {
                    SourceDocumentType = integrationEvent.DocumentType,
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
}
