using IncomeExpenses.DataAccess;
using IncomeExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace IncomeExpenses.Api.Services;

public sealed class DocumentNumberService : IDocumentNumberService
{
    private const int MaxAllocationAttempts = 20;
    private readonly IncomeExpensesDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public DocumentNumberService(
        IncomeExpensesDbContext dbContext,
        TimeProvider? timeProvider = null,
        IConfiguration? configuration = null)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider ?? TimeProvider.System;
        var timeZoneId = configuration?["DocumentNumbering:TimeZone"] ?? "Europe/Moscow";
        _timeZone = ResolveTimeZone(timeZoneId);
    }

    public async Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        IncomeExpensesTypes incomeExpensesType,
        CancellationToken cancellationToken = default)
    {
        if (documentId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(documentId));
        }

        if (documentType != DocumentType.IncomeExpensesInput)
        {
            throw new ArgumentException("Тип документа указан неверно.", nameof(documentType));
        }

        var prefix = incomeExpensesType switch
        {
            IncomeExpensesTypes.Income => "ВД",
            IncomeExpensesTypes.Expenses => "ВР",
            _ => throw new ArgumentException(
                "Для документа ввода нужно указать вид дохода или расхода.",
                nameof(incomeExpensesType))
        };
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var year = TimeZoneInfo.ConvertTimeFromUtc(now, _timeZone).Year;

        for (var attempt = 1; attempt <= MaxAllocationAttempts; attempt += 1)
        {
            var sequence = await _dbContext.DocumentNumberSequences
                .FirstOrDefaultAsync(
                    x => x.Year == year && x.Prefix == prefix,
                    cancellationToken);
            if (sequence is null)
            {
                sequence = new DocumentNumberSequence
                {
                    Year = year,
                    Prefix = prefix,
                    LastValue = 1
                };
                _dbContext.DocumentNumberSequences.Add(sequence);
            }
            else
            {
                sequence.LastValue += 1;
            }

            var number = $"{prefix}{sequence.LastValue:D6}";
            var registry = new DocumentNumberRegistry
            {
                DocumentId = documentId,
                DocumentType = documentType,
                Year = year,
                Prefix = prefix,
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

        throw new InvalidOperationException(
            "Не удалось выделить номер документа. Повторите попытку.");
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
