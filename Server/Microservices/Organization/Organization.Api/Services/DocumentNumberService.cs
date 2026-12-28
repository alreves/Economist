using Organization.Api.Models;
using Organization.DataAccess;
using Organization.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Organization.Api.Services;

public class DocumentNumberService : IDocumentNumberService
{
    private const int MaxAllocationAttempts = 20;
    private const int MaxSequenceValue = 999_999_999;

    private readonly OrganizationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public DocumentNumberService(
        OrganizationDbContext dbContext,
        TimeProvider? timeProvider = null,
        IConfiguration? configuration = null)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider ?? TimeProvider.System;
        var timeZoneId = configuration?["DocumentNumbering:TimeZone"] ?? "Europe/Moscow";
        _timeZone = ResolveTimeZone(timeZoneId);
    }

    public string GetPrefix(
        DocumentType documentType,
        IncomeExpensesTypes? incomeExpensesType = null)
    {
        return documentType switch
        {
            DocumentType.IncomeExpensesInput when incomeExpensesType == IncomeExpensesTypes.Income => "ВД",
            DocumentType.IncomeExpensesInput when incomeExpensesType == IncomeExpensesTypes.Expenses => "ВР",
            DocumentType.IncomeExpensesInput => throw new ArgumentException(
                "Для документа ввода нужно указать вид дохода или расхода.",
                nameof(incomeExpensesType)),
            DocumentType.ConditionallyFixedExpense => "УП",
            DocumentType.SubdivisionCharacteristicDocument => "ХР",
            DocumentType.SubdivisionServiceProvisionDocument => "ОУ",
            DocumentType.ActualServiceQuantityDocument => "КУ",
            DocumentType.ServiceCostCalculationDocument => "РС",
            _ => throw new ArgumentException("Тип документа указан неверно.", nameof(documentType))
        };
    }

    public async Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        IncomeExpensesTypes? incomeExpensesType = null,
        CancellationToken cancellationToken = default)
    {
        if (documentId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(documentId));
        }

        var prefix = GetPrefix(documentType, incomeExpensesType);
        ValidatePrefix(prefix);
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
                if (sequence.LastValue >= MaxSequenceValue)
                {
                    throw new InvalidOperationException(
                        "Исчерпан диапазон номеров документов для выбранного типа и года.");
                }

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

    private static void ValidatePrefix(string prefix)
    {
        if (prefix.Length != 2 || prefix.Any(x =>
                !(x is >= 'А' and <= 'Я') && x != 'Ё'))
        {
            throw new ArgumentException(
                "Префикс номера должен состоять из двух заглавных букв русского алфавита.",
                nameof(prefix));
        }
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
