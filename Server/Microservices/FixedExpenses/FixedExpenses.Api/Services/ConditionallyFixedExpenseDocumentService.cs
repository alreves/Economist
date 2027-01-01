using System.Text.Json;
using Economist.Articles;
using Economist.Messaging;
using Economist.Documents;
using FixedExpenses.Api.Models;
using Economist.Organization;
using FixedExpenses.DataAccess;
using FixedExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace FixedExpenses.Api.Services;

public sealed class ConditionallyFixedExpenseDocumentService
    : IConditionallyFixedExpenseDocumentService
{
    private const decimal MaxTotalAmount = 999_999_999_999.99m;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly FixedExpensesDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IOrganizationDirectoryClient _organizationDirectoryClient;
    private readonly IArticlesDirectoryClient _articleClient;

    public ConditionallyFixedExpenseDocumentService(
        FixedExpensesDbContext dbContext,
        IDocumentIdService documentIdService,
        IDocumentNumberService documentNumberService,
        IOrganizationDirectoryClient organizationDirectoryClient,
        IArticlesDirectoryClient articleClient)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService;
        _documentNumberService = documentNumberService;
        _organizationDirectoryClient = organizationDirectoryClient;
        _articleClient = articleClient;
    }

    public async Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByMonthAsync(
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

    public async Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByPeriodAsync(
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

        var start = from;
        var end = to.AddDays(1);
        return (await GetPageByDateRangeAsync(
            start,
            end,
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<PagedResult<ConditionallyFixedExpenseDocumentListItemDto>> GetPageByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var start = new DateOnly(year, month, 1);
        return await GetPageByDateRangeAsync(
            start,
            start.AddMonths(1),
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    public async Task<PagedResult<ConditionallyFixedExpenseDocumentListItemDto>> GetPageByPeriodAsync(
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
            from,
            to.AddDays(1),
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    private async Task<PagedResult<ConditionallyFixedExpenseDocumentListItemDto>>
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

        if (sortBy == DocumentListSortField.Subdivision)
        {
            throw new ArgumentException(
                "Документы с несколькими подразделениями нельзя сортировать по подразделению.",
                nameof(sortBy));
        }

        var query = _dbContext.ConditionallyFixedExpenseDocuments
            .AsNoTracking()
            .Where(x => x.OperationDate >= start && x.OperationDate < end);
        var ordered = sortBy switch
        {
            DocumentListSortField.Number => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.DocumentNumber)
                : query.OrderByDescending(x => x.DocumentNumber),
            DocumentListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.OperationDate)
                : query.OrderByDescending(x => x.OperationDate),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
            ? ordered.ThenBy(x => x.Id)
            : ordered.ThenByDescending(x => x.Id);
        var pageRequest = PageRequest.From(page, pageSize);
        var projected = orderedWithTieBreaker
            .Select(x => new ConditionallyFixedExpenseDocumentListItemDto
            {
                Id = x.Id,
                OperationDate = x.OperationDate,
                DocumentNumber = x.DocumentNumber,
                ArticleId = x.ArticleId,
                ArticleName = x.ArticleName,
                CharacteristicId = x.CharacteristicId,
                CharacteristicName = x.CharacteristicName,
                CharacteristicUnit = x.CharacteristicUnit,
                TotalAmount = x.TotalAmount,
                SubdivisionCount = x.Allocations.Count,
                SubdivisionNames = x.Allocations
                    .OrderBy(allocation => allocation.SubdivisionName)
                    .Select(allocation => allocation.SubdivisionName)
                    .ToList()
            });
        var totalCount = pageRequest.IsPaged
            ? await projected.LongCountAsync(cancellationToken)
            : 0;
        var documents = await pageRequest.Apply(projected).ToListAsync(cancellationToken);
        if (!pageRequest.IsPaged) totalCount = documents.Count;
        return new PagedResult<ConditionallyFixedExpenseDocumentListItemDto>
        {
            Items = documents,
            Pagination = pageRequest.ToPageInfo(totalCount)
        };
    }

    public async Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default)
    {
        var latestDate = await _dbContext.ConditionallyFixedExpenseDocuments
            .AsNoTracking()
            .OrderByDescending(x => x.OperationDate)
            .Select(x => x.OperationDate)
            .FirstOrDefaultAsync(cancellationToken);
        return latestDate == default
            ? null
            : new DateOnly(latestDate.Year, latestDate.Month, 1);
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        return document is null ? null : MapToDetailsDto(document);
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentRequest model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        ValidateModel(model);
        var article = await ResolveArticleAsync(model.ArticleId, cancellationToken);
        var characteristic = await ResolveCharacteristicAsync(
            model.CharacteristicId,
            cancellationToken);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        var characteristicValues = await ResolveCharacteristicValuesAsync(
            model,
            subdivisions,
            cancellationToken);
        var shares = CalculateShares(model, characteristicValues);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.ConditionallyFixedExpense,
            cancellationToken);
        var documentNumber = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.ConditionallyFixedExpense,
            cancellationToken);
        var now = DateTime.UtcNow;
        var document = new ConditionallyFixedExpenseDocument
        {
            Id = documentId,
            OperationDate = model.OperationDate,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            ArticleId = model.ArticleId,
            ArticleName = article.Name,
            CharacteristicId = characteristic.Id,
            CharacteristicName = characteristic.Name,
            CharacteristicUnit = characteristic.Unit,
            TotalAmount = model.TotalAmount,
            CreatedAt = now,
            CreatedBy = DocumentAudit.NormalizeActor(createdBy)
        };

        foreach (var share in shares)
        {
            AddAllocation(document, subdivisions[share.SubdivisionId], share);
        }

        AddRegisterOutboxMessage(document, false, now);
        _dbContext.ConditionallyFixedExpenseDocuments.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDetailsDto(document);
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentRequest model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        ValidateModel(model);
        var document = await TrackedDetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (document is null)
        {
            return null;
        }

        var article = await ResolveArticleAsync(model.ArticleId, cancellationToken);
        var characteristic = await ResolveCharacteristicAsync(
            model.CharacteristicId,
            cancellationToken);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        var characteristicValues = await ResolveCharacteristicValuesAsync(
            model,
            subdivisions,
            cancellationToken);
        var shares = CalculateShares(model, characteristicValues);
        var now = DateTime.UtcNow;

        _dbContext.ConditionallyFixedExpenseAllocations.RemoveRange(document.Allocations);
        document.Allocations.Clear();
        document.OperationDate = model.OperationDate;
        document.ArticleId = model.ArticleId;
        document.ArticleName = article.Name;
        document.CharacteristicId = characteristic.Id;
        document.CharacteristicName = characteristic.Name;
        document.CharacteristicUnit = characteristic.Unit;
        document.TotalAmount = model.TotalAmount;
        document.UpdatedAt = now;
        document.UpdatedBy = DocumentAudit.NormalizeActor(updatedBy);

        foreach (var share in shares)
        {
            AddAllocation(document, subdivisions[share.SubdivisionId], share);
        }

        AddRegisterOutboxMessage(document, false, now);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDetailsDto(document);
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

        AddRegisterOutboxMessage(document, true, DateTime.UtcNow);
        _dbContext.ConditionallyFixedExpenseDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private IQueryable<ConditionallyFixedExpenseDocument> DetailsQuery() =>
        _dbContext.ConditionallyFixedExpenseDocuments
            .AsNoTracking()
            .Include(x => x.Allocations);

    private IQueryable<ConditionallyFixedExpenseDocument> TrackedDetailsQuery() =>
        _dbContext.ConditionallyFixedExpenseDocuments
            .Include(x => x.Allocations);

    private async Task<OrganizationCharacteristic> ResolveCharacteristicAsync(
        int characteristicId,
        CancellationToken cancellationToken)
    {
        return await _organizationDirectoryClient.GetCharacteristicAsync(
                characteristicId,
                cancellationToken)
            ?? throw new ArgumentException(
                "Характеристика для распределения не найдена.",
                nameof(characteristicId));
    }

    private async Task<ArticleInfo> ResolveArticleAsync(
        int articleId,
        CancellationToken cancellationToken)
    {
        var article = await _articleClient.GetByIdAsync(articleId, cancellationToken)
            ?? throw new ArgumentException("Статья расходов не найдена.", nameof(articleId));
        if (article.IsFolder || article.TypeId != 2)
        {
            throw new ArgumentException(
                "Для условно-постоянного расхода нужна статья типа «Расход».",
                nameof(articleId));
        }

        return article;
    }

    private async Task<IReadOnlyDictionary<int, OrganizationSubdivision>> ResolveSubdivisionsAsync(
        SaveConditionallyFixedExpenseDocumentRequest model,
        CancellationToken cancellationToken)
    {
        var ids = model.SubdivisionIds.Distinct().ToList();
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

    private async Task<IReadOnlyDictionary<int, decimal>> ResolveCharacteristicValuesAsync(
        SaveConditionallyFixedExpenseDocumentRequest model,
        IReadOnlyDictionary<int, OrganizationSubdivision> subdivisions,
        CancellationToken cancellationToken)
    {
        var latestBySubdivision = await _organizationDirectoryClient.GetCharacteristicValuesAsync(
            model.SubdivisionIds,
            model.CharacteristicId,
            model.OperationDate,
            cancellationToken);
        var invalidSubdivisions = model.SubdivisionIds
            .Where(id => !latestBySubdivision.TryGetValue(id, out var value) || value <= 0)
            .Select(id => subdivisions[id].Name)
            .ToList();
        if (invalidSubdivisions.Count > 0)
        {
            throw new ArgumentException(
                $"Не задано положительное значение характеристики на дату документа для подразделений: {string.Join(", ", invalidSubdivisions)}.",
                nameof(model));
        }

        return latestBySubdivision;
    }

    private static List<AllocationShare> CalculateShares(
        SaveConditionallyFixedExpenseDocumentRequest model,
        IReadOnlyDictionary<int, decimal> characteristicValues)
    {
        var totalCents = decimal.ToInt64(model.TotalAmount * 100m);
        var totalWeight = model.SubdivisionIds.Sum(id => characteristicValues[id]);
        var parts = model.SubdivisionIds
            .Select((subdivisionId, index) =>
            {
                var characteristicValue = characteristicValues[subdivisionId];
                var rawCents = (characteristicValue / totalWeight) * totalCents;
                var wholeCents = decimal.ToInt64(decimal.Floor(rawCents));
                return new AllocationShare
                {
                    SubdivisionId = subdivisionId,
                    CharacteristicValue = characteristicValue,
                    Index = index,
                    Cents = wholeCents,
                    Fraction = rawCents - wholeCents
                };
            })
            .ToList();
        var remainder = totalCents - parts.Sum(x => x.Cents);
        foreach (var part in parts
            .OrderByDescending(x => x.Fraction)
            .ThenBy(x => x.Index)
            .Take((int)remainder))
        {
            part.Cents += 1;
        }

        if (parts.Any(x => x.Cents <= 0))
        {
            throw new ArgumentException(
                "Сумма слишком мала для распределения на всех выбранных подразделений.",
                nameof(model));
        }

        return parts;
    }

    private static void AddAllocation(
        ConditionallyFixedExpenseDocument document,
        OrganizationSubdivision subdivision,
        AllocationShare share)
    {
        document.Allocations.Add(new ConditionallyFixedExpenseAllocation
        {
            DocumentId = document.Id,
            Document = document,
            SubdivisionId = subdivision.Id,
            SubdivisionName = subdivision.Name,
            CharacteristicValue = share.CharacteristicValue,
            Amount = share.Cents / 100m
        });
    }

    private void AddRegisterOutboxMessage(
        ConditionallyFixedExpenseDocument document,
        bool deleted,
        DateTime occurredAtUtc)
    {
        IReadOnlyList<RegisterDocumentLine> lines = deleted
            ? []
            : document.Allocations.Select(allocation => new RegisterDocumentLine(
                allocation.SubdivisionId,
                allocation.SubdivisionName,
                document.ArticleId,
                document.ArticleName,
                (int)IncomeExpensesLineType.Expenses,
                allocation.Amount,
                (int)IncomeExpenseKind.Own,
                allocation.SubdivisionId,
                allocation.SubdivisionName)).ToList();
        var integrationEvent = new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            DocumentType.ConditionallyFixedExpense.ToString(),
            document.Id,
            document.DocumentNumber,
            occurredAtUtc.Ticks,
            deleted,
            document.OperationDate,
            lines,
            occurredAtUtc);
        _dbContext.OutboxMessages.Add(OutboxMessage.Create(
            MessagingTopics.IncomeExpensesRegister,
            $"conditionally-fixed-expense:{document.Id}",
            integrationEvent.GetType().Name,
            JsonSerializer.Serialize(integrationEvent, JsonOptions),
            occurredAtUtc));
    }

    private static void ValidateModel(SaveConditionallyFixedExpenseDocumentRequest model)
    {
        DocumentPeriod.EnsureValidMonth(model.OperationDate.Year, model.OperationDate.Month);
        if (model.ArticleId <= 0)
        {
            throw new ArgumentException("Выберите статью расходов.", nameof(model));
        }

        if (model.CharacteristicId <= 0)
        {
            throw new ArgumentException(
                "Выберите характеристику для распределения.",
                nameof(model));
        }

        if (model.TotalAmount is <= 0 or > MaxTotalAmount
            || decimal.Round(model.TotalAmount, 2) != model.TotalAmount)
        {
            throw new ArgumentException(
                "Укажите положительную сумму не более чем с двумя знаками после запятой.",
                nameof(model));
        }

        if (model.SubdivisionIds is null || model.SubdivisionIds.Count == 0)
        {
            throw new ArgumentException("Добавьте хотя бы одно подразделение.", nameof(model));
        }

        if (model.SubdivisionIds.Count > 100)
        {
            throw new ArgumentException(
                "Нельзя распределить расход более чем на 100 подразделений.",
                nameof(model));
        }

        if (model.SubdivisionIds.Any(x => x <= 0)
            || model.SubdivisionIds.Distinct().Count() != model.SubdivisionIds.Count)
        {
            throw new ArgumentException(
                "Подразделения указаны неверно или повторяются.",
                nameof(model));
        }
    }

    private static ConditionallyFixedExpenseDocumentDetailsDto MapToDetailsDto(
        ConditionallyFixedExpenseDocument document) => new()
    {
        Id = document.Id,
        OperationDate = document.OperationDate,
        DocumentNumber = document.DocumentNumber,
        DocumentNumberYear = document.DocumentNumberYear,
        ArticleId = document.ArticleId,
        ArticleName = document.ArticleName,
        CharacteristicId = document.CharacteristicId,
        CharacteristicName = document.CharacteristicName,
        CharacteristicUnit = document.CharacteristicUnit,
        TotalAmount = document.TotalAmount,
        Allocations = document.Allocations
            .OrderBy(x => x.SubdivisionName)
            .Select(x => new ConditionallyFixedExpenseAllocationDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                CharacteristicValue = x.CharacteristicValue,
                Amount = x.Amount
            })
            .ToList(),
        CreatedAt = document.CreatedAt,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt,
        UpdatedBy = document.UpdatedBy
    };

    private static class IncomeExpensesLineType
    {
        public const int Expenses = 2;
    }

    private sealed class AllocationShare
    {
        public int SubdivisionId { get; init; }
        public decimal CharacteristicValue { get; init; }
        public int Index { get; init; }
        public long Cents { get; set; }
        public decimal Fraction { get; init; }
    }
}
