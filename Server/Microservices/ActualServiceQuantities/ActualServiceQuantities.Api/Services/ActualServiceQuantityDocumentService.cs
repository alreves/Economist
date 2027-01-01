using Economist.Documents;
using ActualServiceQuantities.Api.Models;
using Economist.Organization;
using ActualServiceQuantities.Api.Register;
using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ActualServiceQuantities.Api.Services;

public sealed class ActualServiceQuantityDocumentService
    : IActualServiceQuantityDocumentService
{
    private const int MaximumRecipients = 100;
    private const decimal MaximumQuantity = 999_999_999.9999m;
    private const decimal MinimumQuantity = 0.0001m;
    private readonly ActualServiceQuantitiesDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IOrganizationDirectoryClient _organizationDirectoryClient;

    public ActualServiceQuantityDocumentService(
        ActualServiceQuantitiesDbContext dbContext,
        IDocumentIdService documentIdService,
        IDocumentNumberService documentNumberService,
        IOrganizationDirectoryClient organizationDirectoryClient)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService;
        _documentNumberService = documentNumberService;
        _organizationDirectoryClient = organizationDirectoryClient;
    }

    public async Task<IReadOnlyList<ActualServiceQuantityDocumentListItemDto>> GetListByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var start = new DateOnly(year, month, 1);
        return (await GetPageByDateRangeAsync(
            start,
            start.AddMonths(1),
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<IReadOnlyList<ActualServiceQuantityDocumentListItemDto>> GetListByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw new ArgumentException(
                "Дата окончания периода не может быть раньше даты начала.",
                nameof(to));
        }

        var start = new DateOnly(from.Year, from.Month, 1);
        var end = new DateOnly(to.Year, to.Month, 1).AddMonths(1);
        return (await GetPageByDateRangeAsync(
            start,
            end,
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<PagedResult<ActualServiceQuantityDocumentListItemDto>> GetPageByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        return await GetPageByDateRangeAsync(
            new DateOnly(year, month, 1),
            new DateOnly(year, month, 1).AddMonths(1),
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    public async Task<PagedResult<ActualServiceQuantityDocumentListItemDto>> GetPageByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        if (to < from)
        {
            throw new ArgumentException(
                "Дата окончания периода не может быть раньше даты начала.",
                nameof(to));
        }

        return await GetPageByDateRangeAsync(
            new DateOnly(from.Year, from.Month, 1),
            new DateOnly(to.Year, to.Month, 1).AddMonths(1),
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    private async Task<PagedResult<ActualServiceQuantityDocumentListItemDto>>
        GetPageByDateRangeAsync(
            DateOnly start,
            DateOnly end,
            DocumentListSortField sortBy,
            DocumentSortDirection sortDirection,
            CancellationToken cancellationToken,
            int? page = null,
            int? pageSize = null)
    {
        if (!Enum.IsDefined(sortBy) || !Enum.IsDefined(sortDirection))
        {
            throw new ArgumentException(
                "Параметры сортировки документов указаны неверно.",
                nameof(sortBy));
        }

        var query = _dbContext.ActualServiceQuantityDocuments
            .AsNoTracking()
            .Where(x => x.PeriodMonth >= start && x.PeriodMonth < end);
        var ordered = sortBy switch
        {
            DocumentListSortField.Number => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.DocumentNumber)
                : query.OrderByDescending(x => x.DocumentNumber),
            DocumentListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.PeriodMonth)
                : query.OrderByDescending(x => x.PeriodMonth),
            DocumentListSortField.Subdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.SourceSubdivisionName)
                : query.OrderByDescending(x => x.SourceSubdivisionName),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
            ? ordered.ThenBy(x => x.Id)
            : ordered.ThenByDescending(x => x.Id);
        var pageRequest = PageRequest.From(page, pageSize);
        var projected = orderedWithTieBreaker
            .Select(x => new ActualServiceQuantityDocumentListItemDto
            {
                Id = x.Id,
                PeriodMonth = x.PeriodMonth,
                DocumentNumber = x.DocumentNumber,
                SourceSubdivisionName = x.SourceSubdivisionName,
                ProvidedServiceName = x.ProvidedServiceName,
                RecipientCount = x.Lines.Count(),
                TotalQuantity = x.Lines.Sum(line => line.Quantity)
            });
        var totalCount = pageRequest.IsPaged
            ? await projected.LongCountAsync(cancellationToken)
            : 0;
        var items = await pageRequest.Apply(projected).ToListAsync(cancellationToken);
        if (!pageRequest.IsPaged) totalCount = items.Count;
        return new PagedResult<ActualServiceQuantityDocumentListItemDto>
        {
            Items = items,
            Pagination = pageRequest.ToPageInfo(totalCount)
        };
    }

    public async Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default)
    {
        var latest = await _dbContext.ActualServiceQuantityDocuments
            .AsNoTracking()
            .OrderByDescending(x => x.PeriodMonth)
            .Select(x => x.PeriodMonth)
            .FirstOrDefaultAsync(cancellationToken);
        return latest == default ? null : latest;
    }

    public async Task<ActualServiceQuantityDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        return document is null ? null : MapToDto(document);
    }

    public async Task<IReadOnlyList<ActualServiceQuantityMonthTotalDto>> GetMonthTotalsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var periodMonth = new DateOnly(year, month, 1);
        return await (
                from document in _dbContext.ActualServiceQuantityDocuments.AsNoTracking()
                where document.PeriodMonth == periodMonth
                from line in document.Lines
                select new ActualServiceQuantityMonthTotalDto
                {
                    SourceSubdivisionId = document.SourceSubdivisionId,
                    SourceSubdivisionName = document.SourceSubdivisionName,
                    ProvidedServiceId = document.ProvidedServiceId,
                    ProvidedServiceName = document.ProvidedServiceName,
                    RecipientSubdivisionId = line.RecipientSubdivisionId,
                    RecipientSubdivisionName = line.RecipientSubdivisionName,
                    Quantity = line.Quantity
                })
            .OrderBy(x => x.SourceSubdivisionName)
            .ThenBy(x => x.ProvidedServiceName)
            .ThenBy(x => x.RecipientSubdivisionName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SubdivisionOptionDto>> GetRecentSubdivisionsAsync(
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(limit),
                "Количество недавних подразделений должно быть от 1 до 20.");
        }

        var sourceActivity = _dbContext.ActualServiceQuantityDocuments
            .AsNoTracking()
            .Select(x => new
            {
                SubdivisionId = x.SourceSubdivisionId,
                ActivityAt = x.UpdatedAt ?? x.CreatedAt,
                DocumentId = x.Id
            });
        var recipientActivity = _dbContext.ActualServiceQuantityDocuments
            .AsNoTracking()
            .SelectMany(
                x => x.Lines,
                (document, line) => new
                {
                    SubdivisionId = line.RecipientSubdivisionId,
                    ActivityAt = document.UpdatedAt ?? document.CreatedAt,
                    DocumentId = document.Id
                });

        var recentIds = await sourceActivity
            .Concat(recipientActivity)
            .GroupBy(x => x.SubdivisionId)
            .Select(group => new
            {
                SubdivisionId = group.Key,
                ActivityAt = group.Max(x => x.ActivityAt),
                DocumentId = group.Max(x => x.DocumentId)
            })
            .OrderByDescending(x => x.ActivityAt)
            .ThenByDescending(x => x.DocumentId)
            .Take(limit)
            .Select(x => x.SubdivisionId)
            .ToListAsync(cancellationToken);

        var subdivisionsById = await _organizationDirectoryClient.GetSubdivisionsAsync(
            recentIds,
            cancellationToken);
        return recentIds
            .Where(subdivisionsById.ContainsKey)
            .Select(id => new SubdivisionOptionDto
            {
                Id = subdivisionsById[id].Id,
                Name = subdivisionsById[id].Name
            })
            .ToList();
    }

    public async Task<ActualServiceQuantityDocumentDto> CreateAsync(
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var periodMonth = ValidateModel(model);
        var service = await ResolveProvidedServiceAsync(model.ProvidedServiceId, cancellationToken);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        await EnsureRecipientsAreAvailableAsync(
            model.SourceSubdivisionId,
            subdivisions[model.SourceSubdivisionId].Name,
            periodMonth,
            model.Lines.Select(x => x.RecipientSubdivisionId).ToList(),
            null,
            cancellationToken);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.ActualServiceQuantityDocument,
            cancellationToken);
        var documentNumber = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.ActualServiceQuantityDocument,
            cancellationToken);
        var now = DateTime.UtcNow;
        var document = new ActualServiceQuantityDocument
        {
            Id = documentId,
            PeriodMonth = periodMonth,
            SourceSubdivisionId = model.SourceSubdivisionId,
            SourceSubdivisionName = subdivisions[model.SourceSubdivisionId].Name,
            ProvidedServiceId = service.Id,
            ProvidedService = service,
            ProvidedServiceName = service.Name,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            CreatedAt = now,
            CreatedBy = DocumentAudit.NormalizeActor(createdBy)
        };

        foreach (var line in model.Lines)
        {
            var subdivision = subdivisions[line.RecipientSubdivisionId];
            document.Lines.Add(new ActualServiceQuantityLine
            {
                SourceSubdivisionId = model.SourceSubdivisionId,
                PeriodMonth = periodMonth,
                RecipientSubdivisionId = subdivision.Id,
                RecipientSubdivisionName = subdivision.Name,
                Quantity = RoundQuantity(line.Quantity)
            });
        }

        AddRegisterOutboxMessage(document, false, now);
        AddExpenseDistributionOutboxMessage(document, false, now);
        _dbContext.ActualServiceQuantityDocuments.Add(document);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsRecipientPairConflict(ex))
        {
            throw new InvalidOperationException(
                "Для одного из получателей уже зарегистрирован документ от этого источника в выбранном месяце.",
                ex);
        }

        return MapToDto(document);
    }

    public async Task<ActualServiceQuantityDocumentDto?> UpdateAsync(
        ulong id,
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        var periodMonth = ValidateModel(model);
        var document = await TrackedDetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return null;
        }

        var service = await ResolveProvidedServiceAsync(model.ProvidedServiceId, cancellationToken);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        await EnsureRecipientsAreAvailableAsync(
            model.SourceSubdivisionId,
            subdivisions[model.SourceSubdivisionId].Name,
            periodMonth,
            model.Lines.Select(x => x.RecipientSubdivisionId).ToList(),
            id,
            cancellationToken);

        var requestedRecipientIds = model.Lines
            .Select(x => x.RecipientSubdivisionId)
            .ToHashSet();
        var linesByRecipientId = document.Lines.ToDictionary(x => x.RecipientSubdivisionId);
        foreach (var line in document.Lines
            .Where(x => !requestedRecipientIds.Contains(x.RecipientSubdivisionId))
            .ToList())
        {
            document.Lines.Remove(line);
            _dbContext.ActualServiceQuantityLines.Remove(line);
        }

        foreach (var requestedLine in model.Lines)
        {
            var quantity = RoundQuantity(requestedLine.Quantity);
            if (linesByRecipientId.TryGetValue(
                requestedLine.RecipientSubdivisionId,
                out var existingLine))
            {
                existingLine.SourceSubdivisionId = model.SourceSubdivisionId;
                existingLine.PeriodMonth = periodMonth;
                existingLine.Quantity = quantity;
                continue;
            }

            var subdivision = subdivisions[requestedLine.RecipientSubdivisionId];
            var line = new ActualServiceQuantityLine
            {
                DocumentId = document.Id,
                Document = document,
                SourceSubdivisionId = model.SourceSubdivisionId,
                PeriodMonth = periodMonth,
                RecipientSubdivisionId = subdivision.Id,
                RecipientSubdivisionName = subdivision.Name,
                Quantity = quantity
            };
            document.Lines.Add(line);
            _dbContext.ActualServiceQuantityLines.Add(line);
        }

        var now = DateTime.UtcNow;
        document.PeriodMonth = periodMonth;
        document.SourceSubdivisionId = model.SourceSubdivisionId;
        document.SourceSubdivisionName = subdivisions[model.SourceSubdivisionId].Name;
        document.ProvidedServiceId = service.Id;
        document.ProvidedService = service;
        document.ProvidedServiceName = service.Name;
        document.UpdatedAt = now;
        document.UpdatedBy = DocumentAudit.NormalizeActor(updatedBy);
        AddRegisterOutboxMessage(document, false, now);
        AddExpenseDistributionOutboxMessage(document, false, now);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsRecipientPairConflict(ex))
        {
            throw new InvalidOperationException(
                "Для одного из получателей уже зарегистрирован документ от этого источника в выбранном месяце.",
                ex);
        }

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

        var deletedAt = DateTime.UtcNow;
        AddRegisterOutboxMessage(document, true, deletedAt);
        AddExpenseDistributionOutboxMessage(document, true, deletedAt);
        foreach (var line in document.Lines)
        {
            _dbContext.ActualServiceQuantityLines.Remove(line);
        }

        _dbContext.ActualServiceQuantityDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private void AddRegisterOutboxMessage(
        ActualServiceQuantityDocument document,
        bool deleted,
        DateTime occurredAtUtc) =>
        _dbContext.OutboxMessages.Add(
            ActualServiceQuantityRegisterOutboxFactory.CreateMessage(
                document,
                deleted,
                occurredAtUtc));

    private void AddExpenseDistributionOutboxMessage(
        ActualServiceQuantityDocument document,
        bool deleted,
        DateTime occurredAtUtc) =>
        _dbContext.OutboxMessages.Add(
            ExpenseDistributionOutboxFactory.CreateMessage(
                document,
                deleted,
                occurredAtUtc));

    private IQueryable<ActualServiceQuantityDocument> DetailsQuery() =>
        _dbContext.ActualServiceQuantityDocuments
            .AsNoTracking()
            .Include(x => x.Lines);

    private IQueryable<ActualServiceQuantityDocument> TrackedDetailsQuery() =>
        _dbContext.ActualServiceQuantityDocuments.Include(x => x.Lines);

    private async Task<ProvidedService> ResolveProvidedServiceAsync(
        int providedServiceId,
        CancellationToken cancellationToken)
    {
        var service = await _dbContext.ProvidedServices.FirstOrDefaultAsync(
            x => x.Id == providedServiceId && !x.IsFolder,
            cancellationToken);
        if (service is null)
        {
            throw new ArgumentException(
                "Выбранная услуга не найдена или является группой.",
                nameof(providedServiceId));
        }

        return service;
    }

    private async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> ResolveSubdivisionsAsync(
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken)
    {
        var ids = model.Lines
            .Select(x => x.RecipientSubdivisionId)
            .Append(model.SourceSubdivisionId)
            .Distinct()
            .ToList();
        var subdivisions = await _organizationDirectoryClient.GetSubdivisionsAsync(
            ids,
            cancellationToken);
        if (subdivisions.Count != ids.Count)
        {
            throw new ArgumentException(
                "Одно или несколько подразделений не найдены.",
                nameof(model));
        }

        return subdivisions;
    }

    private async Task EnsureRecipientsAreAvailableAsync(
        int sourceSubdivisionId,
        string sourceSubdivisionName,
        DateOnly periodMonth,
        IReadOnlyCollection<int> recipientSubdivisionIds,
        ulong? excludedDocumentId,
        CancellationToken cancellationToken)
    {
        var conflicts = await (
                from document in _dbContext.ActualServiceQuantityDocuments.AsNoTracking()
                where document.SourceSubdivisionId == sourceSubdivisionId
                    && document.PeriodMonth == periodMonth
                    && (!excludedDocumentId.HasValue
                        || document.Id != excludedDocumentId.Value)
                from line in document.Lines
                where recipientSubdivisionIds.Contains(line.RecipientSubdivisionId)
                select line.RecipientSubdivisionName)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (conflicts.Count > 0)
        {
            throw new InvalidOperationException(
                $"Для источника «{sourceSubdivisionName}» в месяце "
                + $"{periodMonth:MM.yyyy} уже зарегистрированы получатели: "
                + $"{string.Join(", ", conflicts)}.");
        }
    }

    private static bool IsRecipientPairConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_ActualServiceQuantityLines_SourceMonthRecipient"
        };

    private static DateOnly ValidateModel(SaveActualServiceQuantityDocumentDto model)
    {
        DocumentPeriod.EnsureValidMonth(model.PeriodMonth.Year, model.PeriodMonth.Month);
        if (model.SourceSubdivisionId <= 0)
        {
            throw new ArgumentException(
                "Выберите подразделение-источник.",
                nameof(model));
        }

        if (model.ProvidedServiceId <= 0)
        {
            throw new ArgumentException("Выберите услугу.", nameof(model));
        }

        if (model.Lines is null || model.Lines.Count == 0)
        {
            throw new ArgumentException(
                "Добавьте хотя бы одно подразделение-получателя.",
                nameof(model));
        }

        if (model.Lines.Count > MaximumRecipients)
        {
            throw new ArgumentException(
                $"Нельзя добавить более {MaximumRecipients} подразделений-получателей.",
                nameof(model));
        }

        var recipientIds = model.Lines
            .Select(x => x.RecipientSubdivisionId)
            .ToList();
        if (recipientIds.Any(x => x <= 0)
            || recipientIds.Distinct().Count() != recipientIds.Count)
        {
            throw new ArgumentException(
                "Подразделения-получатели указаны неверно или повторяются.",
                nameof(model));
        }

        if (recipientIds.Contains(model.SourceSubdivisionId))
        {
            throw new ArgumentException(
                "Подразделение-источник не может быть получателем собственных услуг.",
                nameof(model));
        }

        if (model.Lines.Any(x =>
                RoundQuantity(x.Quantity) < MinimumQuantity
                || RoundQuantity(x.Quantity) > MaximumQuantity))
        {
            throw new ArgumentException(
                "Количество должно быть в диапазоне от 0,0001 до 999 999 999,9999.",
                nameof(model));
        }

        return new DateOnly(model.PeriodMonth.Year, model.PeriodMonth.Month, 1);
    }

    private static decimal RoundQuantity(decimal value) =>
        decimal.Round(value, 4, MidpointRounding.AwayFromZero);

    private static ActualServiceQuantityDocumentDto MapToDto(
        ActualServiceQuantityDocument document) => new()
        {
            Id = document.Id,
            PeriodMonth = document.PeriodMonth,
            DocumentNumber = document.DocumentNumber,
            DocumentNumberYear = document.DocumentNumberYear,
            SourceSubdivisionId = document.SourceSubdivisionId,
            SourceSubdivisionName = document.SourceSubdivisionName,
            ProvidedServiceId = document.ProvidedServiceId,
            ProvidedServiceName = document.ProvidedServiceName,
            Lines = document.Lines
                .OrderBy(x => x.RecipientSubdivisionName)
                .Select(x => new ActualServiceQuantityLineDto
                {
                    Id = x.Id,
                    RecipientSubdivisionId = x.RecipientSubdivisionId,
                    RecipientSubdivisionName = x.RecipientSubdivisionName,
                    Quantity = x.Quantity
                })
                .ToList(),
            CreatedAt = document.CreatedAt,
            CreatedBy = document.CreatedBy,
            UpdatedAt = document.UpdatedAt,
            UpdatedBy = document.UpdatedBy
        };
}
