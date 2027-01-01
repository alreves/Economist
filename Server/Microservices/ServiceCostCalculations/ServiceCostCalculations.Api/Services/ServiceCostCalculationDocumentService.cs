using System.Text.Json;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.Api.Register;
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

    public ServiceCostCalculationDocumentService(
        ServiceCostCalculationsDbContext dbContext,
        IDocumentIdService documentIdService,
        IDocumentNumberService documentNumberService)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService;
        _documentNumberService = documentNumberService;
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
                x.Id,
                x.PeriodMonth,
                x.DocumentNumber,
                x.Status
            })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new ServiceCostCalculationDocumentListItemDto
            {
                Id = row.Id,
                PeriodMonth = row.PeriodMonth,
                DocumentNumber = row.DocumentNumber,
                StatusName = ServiceCostCalculationStatusCatalog.GetName(row.Status)
            };
    }

    public async Task<IReadOnlyList<ServiceCostCalculationDocumentListItemDto>> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var periodFrom = ValidateMonth(from);
        var periodTo = ValidateMonth(to);
        if (periodTo < periodFrom)
        {
            throw new ArgumentException("Дата окончания периода не может быть раньше даты начала.");
        }

        return (await GetPageByPeriodAsync(
            from,
            to,
            cancellationToken)).Items;
    }

    public async Task<PagedResult<ServiceCostCalculationDocumentListItemDto>> GetPageByPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        var periodFrom = ValidateMonth(from);
        var periodTo = ValidateMonth(to);
        if (periodTo < periodFrom)
        {
            throw new ArgumentException("Дата окончания периода не может быть раньше даты начала.");
        }

        var query = _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .Where(x => x.PeriodMonth >= periodFrom && x.PeriodMonth <= periodTo)
            .OrderByDescending(x => x.PeriodMonth)
            .ThenByDescending(x => x.Id);
        var pageRequest = PageRequest.From(page, pageSize);
        var totalCount = pageRequest.IsPaged
            ? await query.LongCountAsync(cancellationToken)
            : 0;
        var rows = await pageRequest.Apply(query)
            .Select(x => new
            {
                x.Id,
                x.PeriodMonth,
                x.DocumentNumber,
                x.Status
            })
            .ToListAsync(cancellationToken);
        var items = rows.Select(x => new ServiceCostCalculationDocumentListItemDto
        {
            Id = x.Id,
            PeriodMonth = x.PeriodMonth,
            DocumentNumber = x.DocumentNumber,
            StatusName = ServiceCostCalculationStatusCatalog.GetName(x.Status)
        }).ToList();
        if (!pageRequest.IsPaged) totalCount = items.Count;
        return new PagedResult<ServiceCostCalculationDocumentListItemDto>
        {
            Items = items,
            Pagination = pageRequest.ToPageInfo(totalCount)
        };
    }

    public async Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default)
    {
        var latest = await _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .OrderByDescending(x => x.PeriodMonth)
            .Select(x => x.PeriodMonth)
            .FirstOrDefaultAsync(cancellationToken);
        return latest == default ? null : latest;
    }

    public async Task<IReadOnlyList<ServiceCostCalculationActivityDto>> GetActivityAsync(
        int limit = 12,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 50)
        {
            throw new ArgumentException(
                "Количество операций должно быть в диапазоне от 1 до 50.",
                nameof(limit));
        }

        var documents = await _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
        if (documents.Count == 0)
        {
            return [];
        }

        var documentIds = documents.Select(x => x.Id).ToList();
        var stages = await _dbContext.ServiceCostCalculationExecutionStages
            .AsNoTracking()
            .Where(x => documentIds.Contains(x.ServiceCostCalculationDocumentId))
            .ToListAsync(cancellationToken);
        var stagesByDocument = stages
            .GroupBy(x => x.ServiceCostCalculationDocumentId)
            .ToDictionary(group => group.Key, group => group.ToList());

        return documents.Select(document =>
        {
            var documentStages = stagesByDocument.GetValueOrDefault(document.Id) ?? [];
            var latestRun = documentStages
                .GroupBy(x => x.CommandId)
                .Select(group => group.ToList())
                .OrderByDescending(run => run.Min(stage => stage.StartedAtUtc))
                .ThenByDescending(run => run.Max(stage => stage.Id))
                .FirstOrDefault();
            var failedStage = latestRun?
                .Where(stage => stage.Status == ServiceCostCalculationStageStatus.Failed)
                .OrderByDescending(stage => stage.ErrorOccurredAtUtc ?? stage.CompletedAtUtc)
                .FirstOrDefault();
            DateTime? startedAtUtc = latestRun is { Count: > 0 }
                ? latestRun.Min(stage => stage.StartedAtUtc)
                : document.Status == ServiceCostCalculationStatus.InProgress
                    ? document.UpdatedAt ?? document.CreatedAt
                    : null;
            DateTime? completedAtUtc = document.Status == ServiceCostCalculationStatus.Processed
                ? latestRun?
                    .Where(stage => stage.CompletedAtUtc.HasValue)
                    .Max(stage => stage.CompletedAtUtc)
                    ?? document.UpdatedAt
                    ?? document.CreatedAt
                : failedStage?.CompletedAtUtc
                    ?? failedStage?.ErrorOccurredAtUtc;
            var lastActivityAtUtc = new[]
                {
                    document.UpdatedAt ?? document.CreatedAt,
                    latestRun?.Max(stage => stage.LastUpdatedAtUtc)
                        ?? document.UpdatedAt
                        ?? document.CreatedAt
                }
                .Max();

            return new ServiceCostCalculationActivityDto
            {
                Id = document.Id,
                DocumentNumber = document.DocumentNumber,
                PeriodMonth = document.PeriodMonth,
                StatusId = (int)document.Status,
                StatusName = ServiceCostCalculationStatusCatalog.GetName(document.Status),
                LastActivityAtUtc = lastActivityAtUtc,
                StartedAtUtc = startedAtUtc,
                CompletedAtUtc = completedAtUtc,
                ErrorMessage = failedStage?.ErrorMessage,
                CanRetry = failedStage is not null
                    && document.Status is ServiceCostCalculationStatus.New
                        or ServiceCostCalculationStatus.InProgress
            };
        }).ToList();
    }

    public async Task<ServiceCostCalculationDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.ServiceCostCalculationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return document is null ? null : MapToDto(document);
    }

    public async Task<IReadOnlyList<ServiceCostCalculationExecutionStageDto>>
        GetExecutionStagesAsync(
            ulong id,
            CancellationToken cancellationToken = default) =>
        await _dbContext.ServiceCostCalculationExecutionStages
            .AsNoTracking()
            .Where(x => x.ServiceCostCalculationDocumentId == id)
            .OrderByDescending(x => x.StartedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new ServiceCostCalculationExecutionStageDto
            {
                Id = x.Id,
                CommandId = x.CommandId.ToString(),
                StageCode = x.StageCode,
                StageName = x.StageName,
                StatusId = (int)x.Status,
                StatusName = x.Status == ServiceCostCalculationStageStatus.Running
                    ? "Выполняется"
                    : x.Status == ServiceCostCalculationStageStatus.Completed
                        ? "Завершён"
                        : "Ошибка",
                Message = x.Message,
                ErrorMessage = x.ErrorMessage,
                Attempts = x.Attempts,
                FailureCount = x.FailureCount,
                StartedAtUtc = x.StartedAtUtc,
                CompletedAtUtc = x.CompletedAtUtc,
                ErrorOccurredAtUtc = x.ErrorOccurredAtUtc,
                LastUpdatedAtUtc = x.LastUpdatedAtUtc
            })
            .ToListAsync(cancellationToken);

    public async Task<ServiceCostCalculationDocumentDto> CreateAsync(
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var periodMonth = ValidateMonth(model.PeriodMonth);
        await EnsureMonthIsAvailableAsync(periodMonth, null, cancellationToken);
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
            CreatedBy = DocumentAudit.NormalizeActor(createdBy)
        };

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
        var document = await _dbContext.ServiceCostCalculationDocuments.FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return null;
        }

        if (document.Status != ServiceCostCalculationStatus.New)
        {
            throw new InvalidOperationException(
                "Изменять можно только необработанный документ. Сначала отмените обработку.");
        }

        await EnsureMonthIsAvailableAsync(periodMonth, id, cancellationToken);
        var now = DateTime.UtcNow;
        document.PeriodMonth = periodMonth;
        document.UpdatedAt = now;
        document.UpdatedBy = DocumentAudit.NormalizeActor(updatedBy);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(document);
    }

    public async Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await _dbContext.ServiceCostCalculationDocuments.FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return false;
        }

        if (document.Status == ServiceCostCalculationStatus.InProgress)
        {
            throw new InvalidOperationException(
                "Нельзя удалить документ во время обработки.");
        }

        if (document.Status == ServiceCostCalculationStatus.Processed)
        {
            ServiceCostCalculationRegisterOutboxFactory.AddMessage(
                _dbContext,
                document,
                [],
                true,
                DateTime.UtcNow);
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

        if (document.Status == ServiceCostCalculationStatus.InProgress
            && !await HasFailedLatestRunAsync(document.Id, cancellationToken))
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

    private Task<bool> HasFailedLatestRunAsync(
        ulong documentId,
        CancellationToken cancellationToken) =>
        _dbContext.ServiceCostCalculationExecutionStages
            .AsNoTracking()
            .Where(x => x.ServiceCostCalculationDocumentId == documentId)
            .OrderByDescending(x => x.StartedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => x.Status == ServiceCostCalculationStageStatus.Failed)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ServiceCostCalculationProcessingResultDto?> RequestCancellationAsync(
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

        if (document.Status != ServiceCostCalculationStatus.Processed)
        {
            throw new InvalidOperationException(
                "Отменить обработку можно только для обработанного документа.");
        }

        var now = DateTime.UtcNow;
        var requestedEvent = new ServiceCostCalculationCancellationRequestedEvent(
            document.Id,
            Guid.NewGuid(),
            now);
        document.Status = ServiceCostCalculationStatus.InProgress;
        document.UpdatedAt = now;
        _dbContext.OutboxMessages.Add(OutboxMessage.Create(
            MessagingTopics.ServiceCostCalculationCancellations,
            $"service-cost-calculation:{document.Id}",
            nameof(ServiceCostCalculationCancellationRequestedEvent),
            JsonSerializer.Serialize(requestedEvent, JsonOptions),
            now));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException(
                "Статус документа уже изменился. Обновите данные.");
        }

        return new ServiceCostCalculationProcessingResultDto
        {
            Id = document.Id,
            StatusId = (int)document.Status,
            StatusName = ServiceCostCalculationStatusCatalog.GetName(document.Status)
        };
    }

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

    private static ServiceCostCalculationDocumentDto MapToDto(
        ServiceCostCalculationDocument document) => new()
    {
        Id = document.Id,
        PeriodMonth = document.PeriodMonth,
        DocumentNumber = document.DocumentNumber,
        DocumentNumberYear = document.DocumentNumberYear,
        StatusId = (int)document.Status,
        StatusName = ServiceCostCalculationStatusCatalog.GetName(document.Status),
        CreatedAt = document.CreatedAt,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt,
        UpdatedBy = document.UpdatedBy
    };
}
