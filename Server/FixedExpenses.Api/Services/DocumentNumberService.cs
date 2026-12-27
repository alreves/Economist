using FixedExpenses.Api.Models;
using FixedExpenses.DataAccess;
using FixedExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace FixedExpenses.Api.Services;

public sealed class DocumentNumberService : IDocumentNumberService
{
    private const string Prefix = "УП";
    private const int MaxSequenceValue = 999_999_999;
    private const int MaxAllocationAttempts = 20;
    private readonly FixedExpensesDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public DocumentNumberService(
        FixedExpensesDbContext dbContext,
        TimeProvider? timeProvider = null,
        IConfiguration? configuration = null)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider ?? TimeProvider.System;
        var timeZoneId = configuration?["DocumentNumbering:TimeZone"] ?? "Europe/Moscow";
        try
        {
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            _timeZone = TimeZoneInfo.Utc;
        }
    }

    public async Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var year = TimeZoneInfo.ConvertTimeFromUtc(now, _timeZone).Year;

        for (var attempt = 1; attempt <= MaxAllocationAttempts; attempt += 1)
        {
            var sequence = await _dbContext.DocumentNumberSequences.FirstOrDefaultAsync(
                x => x.Year == year && x.Prefix == Prefix,
                cancellationToken);
            if (sequence is null)
            {
                sequence = new DocumentNumberSequence
                {
                    Year = year,
                    Prefix = Prefix,
                    LastValue = 1
                };
                _dbContext.DocumentNumberSequences.Add(sequence);
            }
            else
            {
                if (sequence.LastValue >= MaxSequenceValue)
                {
                    throw new InvalidOperationException("Исчерпан диапазон номеров документов.");
                }

                sequence.LastValue += 1;
            }

            var number = $"{Prefix}{sequence.LastValue:D6}";
            var registry = new DocumentNumberRegistry
            {
                DocumentId = documentId,
                DocumentType = documentType,
                Year = year,
                Prefix = Prefix,
                Sequence = sequence.LastValue,
                Number = number,
                CreatedAt = now
            };
            _dbContext.DocumentNumberRegistries.Add(registry);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return new DocumentNumberAllocation(number, year);
            }
            catch (DbUpdateException) when (attempt < MaxAllocationAttempts)
            {
                _dbContext.Entry(sequence).State = EntityState.Detached;
                _dbContext.Entry(registry).State = EntityState.Detached;
            }
        }

        throw new InvalidOperationException("Не удалось выделить номер документа.");
    }
}
