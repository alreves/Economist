using Economist.Documents;
using Microsoft.EntityFrameworkCore;
using ServiceProvision.Api.Models;
using Economist.Organization;
using ServiceProvision.Api.Register;
using ServiceProvision.DataAccess;
using ServiceProvision.DataAccess.Entities;

namespace ServiceProvision.Api.Services;

public sealed class SubdivisionServiceProvisionDocumentService
    : ISubdivisionServiceProvisionDocumentService
{
    private readonly ServiceProvisionDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IOrganizationDirectoryClient _organizationDirectoryClient;

    public SubdivisionServiceProvisionDocumentService(
        ServiceProvisionDbContext dbContext,
        IDocumentIdService documentIdService,
        IDocumentNumberService documentNumberService,
        IOrganizationDirectoryClient organizationDirectoryClient)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService;
        _documentNumberService = documentNumberService;
        _organizationDirectoryClient = organizationDirectoryClient;
    }

    public async Task<IReadOnlyList<SubdivisionServiceProvisionDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var periodMonth = new DateOnly(year, month, 1);
        var documents = await DetailsQuery()
            .Where(x => x.PeriodMonth == periodMonth)
            .OrderByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        return documents.Select(MapToDto).ToList();
    }

    public async Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default)
    {
        var latest = await _dbContext.SubdivisionServiceProvisionDocuments
            .AsNoTracking()
            .OrderByDescending(x => x.PeriodMonth)
            .Select(x => x.PeriodMonth)
            .FirstOrDefaultAsync(cancellationToken);
        return latest == default ? null : latest;
    }

    public async Task<SubdivisionServiceProvisionDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        return document is null ? null : MapToDto(document);
    }

    public async Task<IReadOnlyList<SubdivisionServiceProvisionDocumentListItemDto>> GetListByMonthAsync(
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

    public async Task<IReadOnlyList<SubdivisionServiceProvisionDocumentListItemDto>> GetListByPeriodAsync(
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

    public async Task<PagedResult<SubdivisionServiceProvisionDocumentListItemDto>> GetPageByMonthAsync(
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

    public async Task<PagedResult<SubdivisionServiceProvisionDocumentListItemDto>> GetPageByPeriodAsync(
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

    private async Task<PagedResult<SubdivisionServiceProvisionDocumentListItemDto>>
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

        var query = _dbContext.SubdivisionServiceProvisionDocuments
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
                ? query.OrderBy(x => x.ExecutorSubdivisionName)
                : query.OrderByDescending(x => x.ExecutorSubdivisionName),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
            ? ordered.ThenBy(x => x.Id)
            : ordered.ThenByDescending(x => x.Id);
        var pageRequest = PageRequest.From(page, pageSize);
        var projected = orderedWithTieBreaker
            .Select(x => new SubdivisionServiceProvisionDocumentListItemDto
            {
                Id = x.Id,
                ExecutorSubdivisionId = x.ExecutorSubdivisionId,
                ExecutorSubdivisionName = x.ExecutorSubdivisionName,
                DistributionMethodName = x.DistributionMethod.Name,
                PeriodMonth = x.PeriodMonth,
                DocumentNumber = x.DocumentNumber,
                RecipientCount = x.Recipients.Count(),
                RecipientNames = x.Recipients
                    .OrderBy(recipient => recipient.SubdivisionName)
                    .Select(recipient => recipient.SubdivisionName)
                    .ToList()
            });
        var totalCount = pageRequest.IsPaged
            ? await projected.LongCountAsync(cancellationToken)
            : 0;
        var items = await pageRequest.Apply(projected).ToListAsync(cancellationToken);
        if (!pageRequest.IsPaged) totalCount = items.Count;
        return new PagedResult<SubdivisionServiceProvisionDocumentListItemDto>
        {
            Items = items,
            Pagination = pageRequest.ToPageInfo(totalCount)
        };
    }

    public async Task<SubdivisionServiceProvisionDocumentDto?> GetDetailsByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default) =>
        await GetByIdAsync(id, cancellationToken);

    public async Task<IReadOnlyList<SubdivisionDto>> GetRecentSubdivisionsAsync(
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(limit),
                "Количество недавних подразделений должно быть от 1 до 20.");
        }

        var executionActivity = _dbContext.SubdivisionServiceProvisionDocuments
            .AsNoTracking()
            .Select(x => new
            {
                SubdivisionId = x.ExecutorSubdivisionId,
                ActivityAt = x.UpdatedAt ?? x.CreatedAt,
                DocumentId = x.Id
            });
        var recipientActivity = _dbContext.SubdivisionServiceProvisionDocuments
            .AsNoTracking()
            .SelectMany(
                x => x.Recipients,
                (document, recipient) => new
                {
                    SubdivisionId = recipient.SubdivisionId,
                    ActivityAt = document.UpdatedAt ?? document.CreatedAt,
                    DocumentId = document.Id
                });

        var recentIds = await executionActivity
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
            .Select(id => MapSubdivisionToDto(subdivisionsById[id]))
            .ToList();
    }

    public async Task<IReadOnlyList<ServiceProvisionDistributionMethodDto>> GetDistributionMethodsAsync(
        CancellationToken cancellationToken = default) =>
        await _dbContext.ServiceProvisionDistributionMethods
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new ServiceProvisionDistributionMethodDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ServiceProvisionMonthDistributionMethodDto>>
        GetMonthDistributionMethodsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var periodMonth = new DateOnly(year, month, 1);
        return await _dbContext.SubdivisionServiceProvisionDocuments
            .AsNoTracking()
            .Where(x => x.PeriodMonth == periodMonth)
            .OrderBy(x => x.ExecutorSubdivisionId)
            .Select(x => new ServiceProvisionMonthDistributionMethodDto
            {
                ExecutorSubdivisionId = x.ExecutorSubdivisionId,
                DistributionMethodId = x.DistributionMethodId
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SubdivisionServiceProvisionDocumentDto> CreateAsync(
        SaveSubdivisionServiceProvisionDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var periodMonth = ValidateModel(model);
        var distributionMethod = await ResolveDistributionMethodAsync(
            model.DistributionMethodId,
            cancellationToken);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        await EnsurePeriodIsAvailableAsync(
            model.ExecutorSubdivisionId,
            periodMonth,
            null,
            cancellationToken);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.SubdivisionServiceProvisionDocument,
            cancellationToken);
        var documentNumber = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.SubdivisionServiceProvisionDocument,
            cancellationToken);
        var now = DateTime.UtcNow;
        var document = new SubdivisionServiceProvisionDocument
        {
            Id = documentId,
            ExecutorSubdivisionId = model.ExecutorSubdivisionId,
            ExecutorSubdivisionName = subdivisions[model.ExecutorSubdivisionId].Name,
            DistributionMethodId = distributionMethod.Id,
            DistributionMethod = distributionMethod,
            PeriodMonth = periodMonth,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            CreatedAt = now,
            CreatedBy = DocumentAudit.NormalizeActor(createdBy)
        };

        foreach (var subdivisionId in model.RecipientSubdivisionIds)
        {
            var subdivision = subdivisions[subdivisionId];
            document.Recipients.Add(new SubdivisionServiceProvisionRecipient
            {
                SubdivisionId = subdivision.Id,
                SubdivisionName = subdivision.Name
            });
        }

        AddExpenseDistributionOutboxMessage(document, false, now);
        _dbContext.SubdivisionServiceProvisionDocuments.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(document);
    }

    public async Task<SubdivisionServiceProvisionDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionServiceProvisionDocumentDto model,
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

        var distributionMethod = await ResolveDistributionMethodAsync(
            model.DistributionMethodId,
            cancellationToken);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        await EnsurePeriodIsAvailableAsync(
            model.ExecutorSubdivisionId,
            periodMonth,
            id,
            cancellationToken);
        var requestedIds = model.RecipientSubdivisionIds.ToHashSet();
        var recipientsBySubdivisionId = document.Recipients
            .ToDictionary(x => x.SubdivisionId);
        var recipientsToRemove = document.Recipients
            .Where(x => !requestedIds.Contains(x.SubdivisionId))
            .ToList();
        foreach (var recipient in recipientsToRemove)
        {
            document.Recipients.Remove(recipient);
            _dbContext.SubdivisionServiceProvisionRecipients.Remove(recipient);
        }

        foreach (var subdivisionId in model.RecipientSubdivisionIds)
        {
            if (recipientsBySubdivisionId.ContainsKey(subdivisionId))
            {
                continue;
            }

            var subdivision = subdivisions[subdivisionId];
            var recipient = new SubdivisionServiceProvisionRecipient
            {
                DocumentId = document.Id,
                Document = document,
                SubdivisionId = subdivision.Id,
                SubdivisionName = subdivision.Name
            };
            document.Recipients.Add(recipient);
            _dbContext.SubdivisionServiceProvisionRecipients.Add(recipient);
        }

        var now = DateTime.UtcNow;
        document.ExecutorSubdivisionId = model.ExecutorSubdivisionId;
        document.ExecutorSubdivisionName = subdivisions[model.ExecutorSubdivisionId].Name;
        document.DistributionMethodId = distributionMethod.Id;
        document.DistributionMethod = distributionMethod;
        document.PeriodMonth = periodMonth;
        document.UpdatedAt = now;
        document.UpdatedBy = DocumentAudit.NormalizeActor(updatedBy);
        AddExpenseDistributionOutboxMessage(document, false, now);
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

        AddExpenseDistributionOutboxMessage(document, true, DateTime.UtcNow);
        foreach (var recipient in document.Recipients)
        {
            _dbContext.SubdivisionServiceProvisionRecipients.Remove(recipient);
        }

        _dbContext.SubdivisionServiceProvisionDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private void AddExpenseDistributionOutboxMessage(
        SubdivisionServiceProvisionDocument document,
        bool deleted,
        DateTime occurredAtUtc) =>
        _dbContext.OutboxMessages.Add(
            ExpenseDistributionOutboxFactory.CreateMessage(
                document,
                deleted,
                occurredAtUtc));

    private IQueryable<SubdivisionServiceProvisionDocument> DetailsQuery() =>
        _dbContext.SubdivisionServiceProvisionDocuments
            .AsNoTracking()
            .Include(x => x.Recipients)
            .Include(x => x.DistributionMethod);

    private IQueryable<SubdivisionServiceProvisionDocument> TrackedDetailsQuery() =>
        _dbContext.SubdivisionServiceProvisionDocuments
            .Include(x => x.Recipients)
            .Include(x => x.DistributionMethod);

    private async Task<ServiceProvisionDistributionMethod> ResolveDistributionMethodAsync(
        int distributionMethodId,
        CancellationToken cancellationToken)
    {
        var distributionMethod = await _dbContext.ServiceProvisionDistributionMethods
            .FirstOrDefaultAsync(
                x => x.Id == distributionMethodId,
                cancellationToken);
        if (distributionMethod is null)
        {
            throw new ArgumentException(
                "Выбранный способ распределения не найден.",
                nameof(distributionMethodId));
        }

        return distributionMethod;
    }

    private async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> ResolveSubdivisionsAsync(
        SaveSubdivisionServiceProvisionDocumentDto model,
        CancellationToken cancellationToken)
    {
        var ids = model.RecipientSubdivisionIds
            .Append(model.ExecutorSubdivisionId)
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

    private async Task EnsurePeriodIsAvailableAsync(
        int executorSubdivisionId,
        DateOnly periodMonth,
        ulong? excludedDocumentId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.SubdivisionServiceProvisionDocuments.AnyAsync(
            x => x.ExecutorSubdivisionId == executorSubdivisionId
                && x.PeriodMonth == periodMonth
                && (!excludedDocumentId.HasValue || x.Id != excludedDocumentId.Value),
            cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException(
                "Для этого подразделения за выбранный месяц документ уже создан.");
        }
    }

    private static DateOnly ValidateModel(SaveSubdivisionServiceProvisionDocumentDto model)
    {
        DocumentPeriod.EnsureValidMonth(model.PeriodMonth.Year, model.PeriodMonth.Month);
        if (model.ExecutorSubdivisionId <= 0)
        {
            throw new ArgumentException(
                "Выберите подразделение-исполнителя.",
                nameof(model));
        }

        if (model.DistributionMethodId <= 0)
        {
            throw new ArgumentException(
                "Выберите способ распределения.",
                nameof(model));
        }

        if (model.RecipientSubdivisionIds is null || model.RecipientSubdivisionIds.Count == 0)
        {
            throw new ArgumentException(
                "Выберите хотя бы одно подразделение-получателя.",
                nameof(model));
        }

        if (model.RecipientSubdivisionIds.Count > 100)
        {
            throw new ArgumentException(
                "Нельзя выбрать более 100 подразделений-получателей.",
                nameof(model));
        }

        if (model.RecipientSubdivisionIds.Any(x => x <= 0)
            || model.RecipientSubdivisionIds.Distinct().Count()
                != model.RecipientSubdivisionIds.Count)
        {
            throw new ArgumentException(
                "Подразделения-получатели указаны неверно или повторяются.",
                nameof(model));
        }

        if (model.RecipientSubdivisionIds.Contains(model.ExecutorSubdivisionId))
        {
            throw new ArgumentException(
                "Подразделение-исполнитель не может быть получателем собственных услуг.",
                nameof(model));
        }

        return new DateOnly(model.PeriodMonth.Year, model.PeriodMonth.Month, 1);
    }

    private static SubdivisionServiceProvisionDocumentDto MapToDto(
        SubdivisionServiceProvisionDocument document) => new()
        {
            Id = document.Id,
            ExecutorSubdivisionId = document.ExecutorSubdivisionId,
            ExecutorSubdivisionName = document.ExecutorSubdivisionName,
            DistributionMethodId = document.DistributionMethodId,
            DistributionMethodName = document.DistributionMethod.Name,
            PeriodMonth = document.PeriodMonth,
            DocumentNumber = document.DocumentNumber,
            DocumentNumberYear = document.DocumentNumberYear,
            Recipients = document.Recipients
                .OrderBy(x => x.SubdivisionName)
                .Select(x => new SubdivisionServiceProvisionRecipientDto
                {
                    Id = x.Id,
                    SubdivisionId = x.SubdivisionId,
                    SubdivisionName = x.SubdivisionName
                })
                .ToList(),
            CreatedAt = document.CreatedAt,
            CreatedBy = document.CreatedBy,
            UpdatedAt = document.UpdatedAt,
            UpdatedBy = document.UpdatedBy
        };

    private static SubdivisionDto MapSubdivisionToDto(
        OrganizationSubdivision subdivision) => new()
        {
            Id = subdivision.Id,
            Name = subdivision.Name,
            IsFolder = subdivision.IsFolder
        };
}
