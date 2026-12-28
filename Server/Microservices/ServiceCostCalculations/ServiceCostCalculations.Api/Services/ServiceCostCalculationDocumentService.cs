using System.Text.Json;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Clients;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.DataAccess;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationDocumentService
    : IServiceCostCalculationDocumentService
{
    private const int MinimumYear = 2000;
    private const int MaximumYear = 2100;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ServiceCostCalculationsDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IActualServiceQuantityClient _actualServiceQuantityClient;

    public ServiceCostCalculationDocumentService(
        ServiceCostCalculationsDbContext dbContext,
        IDocumentIdService documentIdService,
        IDocumentNumberService documentNumberService,
        IActualServiceQuantityClient actualServiceQuantityClient)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService;
        _documentNumberService = documentNumberService;
        _actualServiceQuantityClient = actualServiceQuantityClient;
    }

    public async Task<ServiceCostCalculationDocumentListItemDto?> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var periodMonth = ValidateMonth(new DateOnly(year, month, 1));
        var row = await _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .Where(x => x.PeriodMonth == periodMonth)
            .Select(x => new
            {
                Id = x.Id,
                PeriodMonth = x.PeriodMonth,
                DocumentNumber = x.DocumentNumber,
                x.Status,
                LineCount = x.Lines.Count(),
                TotalQuantity = x.Lines.Sum(line => line.Quantity)
            })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new ServiceCostCalculationDocumentListItemDto
            {
                Id = row.Id,
                PeriodMonth = row.PeriodMonth,
                DocumentNumber = row.DocumentNumber,
                StatusName = ServiceCostCalculationStatusCatalog.GetName(row.Status),
                LineCount = row.LineCount,
                TotalQuantity = row.TotalQuantity
            };
    }

    public async Task<ServiceCostCalculationDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        return document is null ? null : MapToDto(document);
    }

    public async Task<ServiceCostCalculationDocumentDto> CreateAsync(
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var periodMonth = ValidateMonth(model.PeriodMonth);
        await EnsureMonthIsAvailableAsync(periodMonth, null, cancellationToken);
        var totals = await _actualServiceQuantityClient.GetMonthTotalsAsync(
            periodMonth.Year,
            periodMonth.Month,
            cancellationToken);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.ServiceCostCalculationDocument,
            cancellationToken);
        var number = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.ServiceCostCalculationDocument,
            cancellationToken);
        var document = new ServiceCostCalculationDocument
        {
            Id = documentId,
            PeriodMonth = periodMonth,
            DocumentNumber = number.Number,
            DocumentNumberYear = number.Year,
            Status = ServiceCostCalculationStatus.New,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = NormalizeActor(createdBy)
        };
        foreach (var line in BuildLines(totals))
        {
            line.DocumentId = document.Id;
            line.Document = document;
            document.Lines.Add(line);
        }

        _dbContext.ServiceCostCalculationDocuments.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(document);
    }

    public async Task<ServiceCostCalculationDocumentDto?> UpdateAsync(
        ulong id,
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        var periodMonth = ValidateMonth(model.PeriodMonth);
        var document = await TrackedDetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return null;
        }

        await EnsureMonthIsAvailableAsync(periodMonth, id, cancellationToken);
        var totals = await _actualServiceQuantityClient.GetMonthTotalsAsync(
            periodMonth.Year,
            periodMonth.Month,
            cancellationToken);
        foreach (var line in document.Lines)
        {
            _dbContext.ServiceCostCalculationLines.Remove(line);
        }

        document.Lines.Clear();
        foreach (var line in BuildLines(totals))
        {
            line.DocumentId = document.Id;
            line.Document = document;
            document.Lines.Add(line);
            _dbContext.ServiceCostCalculationLines.Add(line);
        }

        document.PeriodMonth = periodMonth;
        document.UpdatedAt = DateTime.UtcNow;
        document.UpdatedBy = NormalizeActor(updatedBy);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(document);
    }

    public async Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await TrackedDetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return false;
        }

        foreach (var line in document.Lines)
        {
            _dbContext.ServiceCostCalculationLines.Remove(line);
        }

        _dbContext.ServiceCostCalculationDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ServiceCostCalculationProcessingResultDto?> RequestProcessingAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.ServiceCostCalculationDocuments.FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return null;
        }

        if (document.Status == ServiceCostCalculationStatus.InProgress)
        {
            throw new InvalidOperationException("Обработка документа уже запущена.");
        }

        var now = DateTime.UtcNow;
        var requestedEvent = new ServiceCostCalculationRequestedEvent(
            document.Id,
            Guid.NewGuid(),
            now);
        document.Status = ServiceCostCalculationStatus.InProgress;
        document.UpdatedAt = now;
        _dbContext.OutboxMessages.Add(OutboxMessage.Create(
            MessagingTopics.ServiceCostCalculationCommands,
            $"service-cost-calculation:{document.Id}",
            nameof(ServiceCostCalculationRequestedEvent),
            JsonSerializer.Serialize(requestedEvent, JsonOptions),
            now));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Обработка документа уже запущена.");
        }

        return new ServiceCostCalculationProcessingResultDto
        {
            Id = document.Id,
            StatusId = (int)document.Status,
            StatusName = ServiceCostCalculationStatusCatalog.GetName(document.Status)
        };
    }

    private IQueryable<ServiceCostCalculationDocument> DetailsQuery() =>
        _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .Include(x => x.Lines);

    private IQueryable<ServiceCostCalculationDocument> TrackedDetailsQuery() =>
        _dbContext.ServiceCostCalculationDocuments.Include(x => x.Lines);

    private async Task EnsureMonthIsAvailableAsync(
        DateOnly periodMonth,
        ulong? excludedDocumentId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.ServiceCostCalculationDocuments.AnyAsync(
            x => x.PeriodMonth == periodMonth
                && (!excludedDocumentId.HasValue || x.Id != excludedDocumentId.Value),
            cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException(
                "Документ за выбранный календарный месяц уже создан.");
        }
    }

    private static List<ServiceCostCalculationLine> BuildLines(
        IReadOnlyList<ActualServiceQuantityTotal> totals) =>
        totals
            .GroupBy(x => new
            {
                x.SourceSubdivisionId,
                x.SourceSubdivisionName,
                x.ProvidedServiceId,
                x.ProvidedServiceName,
                x.RecipientSubdivisionId,
                x.RecipientSubdivisionName
            })
            .Select(group => new ServiceCostCalculationLine
            {
                SourceSubdivisionId = group.Key.SourceSubdivisionId,
                SourceSubdivisionName = group.Key.SourceSubdivisionName,
                ProvidedServiceId = group.Key.ProvidedServiceId,
                ProvidedServiceName = group.Key.ProvidedServiceName,
                RecipientSubdivisionId = group.Key.RecipientSubdivisionId,
                RecipientSubdivisionName = group.Key.RecipientSubdivisionName,
                Quantity = RoundQuantity(group.Sum(x => x.Quantity))
            })
            .Where(x => x.Quantity > 0)
            .OrderBy(x => x.SourceSubdivisionName)
            .ThenBy(x => x.ProvidedServiceName)
            .ThenBy(x => x.RecipientSubdivisionName)
            .ToList();

    private static DateOnly ValidateMonth(DateOnly value)
    {
        if (value.Year is < MinimumYear or > MaximumYear)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                $"Год должен быть в диапазоне от {MinimumYear} до {MaximumYear}.");
        }

        if (value.Month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "Месяц должен быть в диапазоне от 1 до 12.");
        }

        return new DateOnly(value.Year, value.Month, 1);
    }

    private static decimal RoundQuantity(decimal value) =>
        decimal.Round(value, 4, MidpointRounding.AwayFromZero);

    private static string? NormalizeActor(string? actor)
    {
        if (string.IsNullOrWhiteSpace(actor))
        {
            return null;
        }

        var trimmed = actor.Trim();
        return trimmed.Length <= 200 ? trimmed : trimmed[..200];
    }

    private static ServiceCostCalculationDocumentDto MapToDto(
        ServiceCostCalculationDocument document)
    {
        var lines = document.Lines
            .OrderBy(x => x.SourceSubdivisionName)
            .ThenBy(x => x.ProvidedServiceName)
            .ThenBy(x => x.RecipientSubdivisionName)
            .Select(x => new ServiceCostCalculationLineDto
            {
                Id = x.Id,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                ProvidedServiceId = x.ProvidedServiceId,
                ProvidedServiceName = x.ProvidedServiceName,
                RecipientSubdivisionId = x.RecipientSubdivisionId,
                RecipientSubdivisionName = x.RecipientSubdivisionName,
                Quantity = x.Quantity
            })
            .ToList();
        return new ServiceCostCalculationDocumentDto
        {
            Id = document.Id,
            PeriodMonth = document.PeriodMonth,
            DocumentNumber = document.DocumentNumber,
            DocumentNumberYear = document.DocumentNumberYear,
            StatusId = (int)document.Status,
            StatusName = ServiceCostCalculationStatusCatalog.GetName(document.Status),
            Lines = lines,
            TotalQuantity = lines.Sum(x => x.Quantity),
            CreatedAt = document.CreatedAt,
            CreatedBy = document.CreatedBy,
            UpdatedAt = document.UpdatedAt,
            UpdatedBy = document.UpdatedBy
        };
    }
}
