using Economist.Articles;
using Economist.Documents;
using Economist.Organization;
using IncomeExpenses.Api.Models;
using IncomeExpenses.Api.Register;
using IncomeExpenses.DataAccess;
using IncomeExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace IncomeExpenses.Api.Services;

public sealed class IncomeExpensesInputService : IIncomeExpensesInputService
{
    private const decimal MaxAmount = 999_999_999_999.99m;
    private readonly IncomeExpensesDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IOrganizationDirectoryClient _organizationDirectoryClient;
    private readonly IArticlesDirectoryClient _articleClient;

    public IncomeExpensesInputService(
        IncomeExpensesDbContext dbContext,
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

    public async Task<IReadOnlyList<IncomeExpensesInputDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        CancellationToken cancellationToken = default)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        if (typeId is IncomeExpensesTypes type && !Enum.IsDefined(type))
        {
            throw new ArgumentException("Вид документа ввода указан неверно.", nameof(typeId));
        }

        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);
        var query = InputDetailsQuery()
            .Where(x => x.OperationDate >= start && x.OperationDate < end);
        if (subdivisionId is int id)
        {
            query = query.Where(x => x.SubdivisionId == id);
        }

        if (typeId is not null)
        {
            query = query.Where(x => x.TypeId == typeId);
        }

        var inputs = await query
            .OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        return inputs.Select(MapToDto).ToList();
    }

    public async Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default)
    {
        var latestDate = await _dbContext.IncomeExpensesInputs
            .AsNoTracking()
            .OrderByDescending(x => x.OperationDate)
            .Select(x => x.OperationDate)
            .FirstOrDefaultAsync(cancellationToken);
        return latestDate == default
            ? null
            : new DateOnly(latestDate.Year, latestDate.Month, 1);
    }

    public async Task<IncomeExpensesInputDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var input = await InputDetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        return input is null ? null : MapToDto(input);
    }

    public async Task<IReadOnlyList<IncomeExpensesInputListItemDto>> GetListByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var start = new DateOnly(year, month, 1);
        return (await GetListByDateRangePageAsync(
            start,
            start.AddMonths(1),
            subdivisionId,
            typeId,
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<IReadOnlyList<IncomeExpensesInputListItemDto>> GetListByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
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
        return (await GetListByDateRangePageAsync(
            start,
            end,
            subdivisionId,
            typeId,
            sortBy,
            sortDirection,
            cancellationToken)).Items;
    }

    public async Task<PagedResult<IncomeExpensesInputListItemDto>> GetListByMonthPageAsync(
        int year,
        int month,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        DocumentPeriod.EnsureValidMonth(year, month);
        var start = new DateOnly(year, month, 1);
        return await GetListByDateRangePageAsync(
            start,
            start.AddMonths(1),
            subdivisionId,
            typeId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    public async Task<PagedResult<IncomeExpensesInputListItemDto>> GetListByPeriodPageAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        IncomeExpensesTypes? typeId = null,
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

        return await GetListByDateRangePageAsync(
            from,
            to.AddDays(1),
            subdivisionId,
            typeId,
            sortBy,
            sortDirection,
            cancellationToken,
            page,
            pageSize);
    }

    public async Task<IncomeExpensesTypeCountsDto> GetTypeCountsByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw new ArgumentException(
                "Дата окончания периода не может быть раньше даты начала.",
                nameof(to));
        }

        var end = to.AddDays(1);
        var query = _dbContext.IncomeExpensesInputs
            .AsNoTracking()
            .Where(x => x.OperationDate >= from && x.OperationDate < end);
        if (subdivisionId is int id)
        {
            query = query.Where(x => x.SubdivisionId == id);
        }

        var counts = await query
            .GroupBy(x => x.TypeId)
            .Select(group => new
            {
                TypeId = group.Key,
                Count = group.Count()
            })
            .ToListAsync(cancellationToken);
        return new IncomeExpensesTypeCountsDto(
            counts.FirstOrDefault(x => x.TypeId == IncomeExpensesTypes.Income)?.Count ?? 0,
            counts.FirstOrDefault(x => x.TypeId == IncomeExpensesTypes.Expenses)?.Count ?? 0);
    }

    private async Task<PagedResult<IncomeExpensesInputListItemDto>> GetListByDateRangePageAsync(
        DateOnly start,
        DateOnly end,
        int? subdivisionId,
        IncomeExpensesTypes? typeId,
        DocumentListSortField sortBy,
        DocumentSortDirection sortDirection,
        CancellationToken cancellationToken,
        int? page = null,
        int? pageSize = null)
    {
        if (typeId is IncomeExpensesTypes type && !Enum.IsDefined(type))
        {
            throw new ArgumentException("Вид документа ввода указан неверно.", nameof(typeId));
        }

        if (!Enum.IsDefined(sortBy) || !Enum.IsDefined(sortDirection))
        {
            throw new ArgumentException(
                "Параметры сортировки документов указаны неверно.",
                nameof(sortBy));
        }

        var query = _dbContext.IncomeExpensesInputs
            .AsNoTracking()
            .Where(x => x.OperationDate >= start && x.OperationDate < end);
        if (subdivisionId is int id)
        {
            query = query.Where(x => x.SubdivisionId == id);
        }

        if (typeId is not null)
        {
            query = query.Where(x => x.TypeId == typeId);
        }

        var ordered = sortBy switch
        {
            DocumentListSortField.Number => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.DocumentNumber)
                : query.OrderByDescending(x => x.DocumentNumber),
            DocumentListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.OperationDate)
                : query.OrderByDescending(x => x.OperationDate),
            DocumentListSortField.Subdivision => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.SubdivisionName)
                : query.OrderByDescending(x => x.SubdivisionName),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
            ? ordered.ThenBy(x => x.Id)
            : ordered.ThenByDescending(x => x.Id);

        var pageRequest = PageRequest.From(page, pageSize);
        var projected = orderedWithTieBreaker
            .Select(x => new IncomeExpensesInputListItemDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                TypeId = x.TypeId,
                OperationDate = x.OperationDate,
                DocumentNumber = x.DocumentNumber,
                LineCount = x.Lines.Count,
                Total = x.Lines.Sum(line => line.Amount)
            });
        var totalCount = pageRequest.IsPaged
            ? await projected.LongCountAsync(cancellationToken)
            : 0;
        var items = await pageRequest.Apply(projected).ToListAsync(cancellationToken);
        if (!pageRequest.IsPaged) totalCount = items.Count;
        return new PagedResult<IncomeExpensesInputListItemDto>
        {
            Items = items,
            Pagination = pageRequest.ToPageInfo(totalCount)
        };
    }

    public async Task<IncomeExpensesInputDetailsDto?> GetDetailsByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var input = await InputDetailsQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        return input is null ? null : MapToDetailsDto(input);
    }

    public async Task<IncomeExpensesInputDto> CreateAsync(
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        ValidateModel(model);
        var subdivision = await ResolveSubdivisionAsync(model.SubdivisionId, cancellationToken);
        var articles = await ResolveArticlesAsync(model.Lines, model.TypeId, cancellationToken);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.IncomeExpensesInput,
            cancellationToken);
        var documentNumber = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.IncomeExpensesInput,
            model.TypeId,
            cancellationToken);
        var now = DateTime.UtcNow;
        var input = new IncomeExpensesInput
        {
            Id = documentId,
            SubdivisionId = subdivision.Id,
            SubdivisionName = subdivision.Name,
            TypeId = model.TypeId,
            OperationDate = model.OperationDate,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            CreatedAt = now,
            CreatedBy = DocumentAudit.NormalizeActor(createdBy)
        };

        foreach (var lineModel in model.Lines)
        {
            var article = articles[lineModel.ArticleId];
            input.Lines.Add(new IncomeExpensesInputLine
            {
                ArticleId = article.Id,
                ArticleName = article.Name,
                Amount = lineModel.Amount
            });
        }

        AddRegisterOutboxMessage(input, false, now);
        _dbContext.IncomeExpensesInputs.Add(input);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(input);
    }

    public async Task<IncomeExpensesInputDto?> UpdateAsync(
        ulong id,
        SaveIncomeExpensesInputDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        ValidateModel(model);
        var input = await TrackedInputQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (input is null)
        {
            return null;
        }

        if (input.TypeId != model.TypeId)
        {
            throw new ArgumentException(
                "Вид документа ввода изменить нельзя. Создайте отдельный документ.",
                nameof(model.TypeId));
        }

        var subdivision = await ResolveSubdivisionAsync(model.SubdivisionId, cancellationToken);
        var articles = await ResolveArticlesAsync(model.Lines, model.TypeId, cancellationToken);
        var requestedIds = model.Lines
            .Where(x => x.Id is not null)
            .Select(x => x.Id!.Value)
            .ToHashSet();
        var existingById = input.Lines.ToDictionary(x => x.Id);
        if (requestedIds.Any(lineId => !existingById.ContainsKey(lineId)))
        {
            throw new ArgumentException(
                "Одна из строк не относится к этому вводу данных.",
                nameof(model.Lines));
        }

        var now = DateTime.UtcNow;
        var linesToRemove = input.Lines
            .Where(x => !requestedIds.Contains(x.Id))
            .ToList();
        foreach (var line in linesToRemove)
        {
            input.Lines.Remove(line);
            _dbContext.IncomeExpensesInputLines.Remove(line);
        }

        input.SubdivisionId = subdivision.Id;
        input.SubdivisionName = subdivision.Name;
        input.OperationDate = model.OperationDate;
        input.UpdatedAt = now;
        input.UpdatedBy = DocumentAudit.NormalizeActor(updatedBy);

        foreach (var lineModel in model.Lines)
        {
            var article = articles[lineModel.ArticleId];
            if (lineModel.Id is int lineId)
            {
                var line = existingById[lineId];
                line.ArticleId = article.Id;
                line.ArticleName = article.Name;
                line.Amount = lineModel.Amount;
            }
            else
            {
                var line = new IncomeExpensesInputLine
                {
                    InputId = input.Id,
                    Input = input,
                    ArticleId = article.Id,
                    ArticleName = article.Name,
                    Amount = lineModel.Amount
                };
                input.Lines.Add(line);
                _dbContext.IncomeExpensesInputLines.Add(line);
            }
        }

        AddRegisterOutboxMessage(input, false, now);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(input);
    }

    public async Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var input = await TrackedInputQuery().FirstOrDefaultAsync(
            x => x.Id == id,
            cancellationToken);
        if (input is null)
        {
            return false;
        }

        AddRegisterOutboxMessage(input, true, DateTime.UtcNow);
        foreach (var line in input.Lines)
        {
            _dbContext.IncomeExpensesInputLines.Remove(line);
        }

        _dbContext.IncomeExpensesInputs.Remove(input);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private IQueryable<IncomeExpensesInput> InputDetailsQuery() =>
        _dbContext.IncomeExpensesInputs.AsNoTracking().Include(x => x.Lines);

    private IQueryable<IncomeExpensesInput> TrackedInputQuery() =>
        _dbContext.IncomeExpensesInputs.Include(x => x.Lines);

    private async Task<OrganizationSubdivision> ResolveSubdivisionAsync(
        int subdivisionId,
        CancellationToken cancellationToken) =>
        await _organizationDirectoryClient.GetSubdivisionAsync(subdivisionId, cancellationToken)
            ?? throw new ArgumentException("Подразделение не найдено.", nameof(subdivisionId));

    private async Task<Dictionary<int, ArticleInfo>> ResolveArticlesAsync(
        IEnumerable<SaveIncomeExpensesInputLineDto> lines,
        IncomeExpensesTypes documentType,
        CancellationToken cancellationToken)
    {
        var articleIds = lines.Select(x => x.ArticleId).Distinct().ToList();
        var articles = (await _articleClient.GetAllAsync(cancellationToken))
            .Where(x => articleIds.Contains(x.Id))
            .ToDictionary(x => x.Id);
        if (articleIds.Any(id => !articles.ContainsKey(id)))
        {
            throw new ArgumentException("Одна из выбранных статей не найдена.");
        }

        foreach (var article in articles.Values)
        {
            if (article.IsFolder)
            {
                throw new ArgumentException("Нельзя выбрать папку в качестве статьи.");
            }

            if (article.TypeId is not int type
                || !Enum.IsDefined((IncomeExpensesTypes)type))
            {
                throw new ArgumentException("У выбранной статьи не указан вид операции.");
            }

            if (type != (int)documentType)
            {
                throw new ArgumentException(
                    $"Статья «{article.Name}» относится к другому виду документа ввода.");
            }
        }

        return articles;
    }

    private void AddRegisterOutboxMessage(
        IncomeExpensesInput input,
        bool deleted,
        DateTime now) =>
        _dbContext.OutboxMessages.Add(
            RegisterDocumentOutboxFactory.CreateForMutation(input, deleted, now));

    private static IncomeExpensesInputDto MapToDto(IncomeExpensesInput input)
    {
        var lines = input.Lines
            .OrderBy(x => x.Id)
            .Select(x => new IncomeExpensesInputLineDto
            {
                Id = x.Id,
                ArticleId = x.ArticleId,
                ArticleName = x.ArticleName,
                Amount = x.Amount
            })
            .ToList();
        return new IncomeExpensesInputDto
        {
            Id = input.Id,
            SubdivisionId = input.SubdivisionId,
            SubdivisionName = input.SubdivisionName,
            TypeId = input.TypeId,
            OperationDate = input.OperationDate,
            DocumentNumber = input.DocumentNumber,
            DocumentNumberYear = input.DocumentNumberYear,
            Lines = lines,
            Total = lines.Sum(x => x.Amount),
            CreatedAt = input.CreatedAt,
            CreatedBy = input.CreatedBy,
            UpdatedAt = input.UpdatedAt,
            UpdatedBy = input.UpdatedBy
        };
    }

    private static IncomeExpensesInputDetailsDto MapToDetailsDto(IncomeExpensesInput input)
    {
        var lines = input.Lines
            .OrderBy(x => x.Id)
            .Select(x => new IncomeExpensesInputLineDto
            {
                Id = x.Id,
                ArticleId = x.ArticleId,
                ArticleName = x.ArticleName,
                Amount = x.Amount
            })
            .ToList();
        return new IncomeExpensesInputDetailsDto
        {
            Id = input.Id,
            SubdivisionId = input.SubdivisionId,
            SubdivisionName = input.SubdivisionName,
            TypeId = input.TypeId,
            OperationDate = input.OperationDate,
            DocumentNumber = input.DocumentNumber,
            DocumentNumberYear = input.DocumentNumberYear,
            Lines = lines,
            Total = lines.Sum(x => x.Amount),
            CreatedAt = input.CreatedAt,
            CreatedBy = input.CreatedBy,
            UpdatedAt = input.UpdatedAt,
            UpdatedBy = input.UpdatedBy
        };
    }

    private static void ValidateModel(SaveIncomeExpensesInputDto model)
    {
        if (!Enum.IsDefined(model.TypeId))
        {
            throw new ArgumentException("Выберите вид документа ввода.", nameof(model.TypeId));
        }

        if (model.OperationDate == default)
        {
            throw new ArgumentException("Укажите дату операции.", nameof(model));
        }

        if (model.OperationDate.Year is < 2000 or > 2100)
        {
            throw new ArgumentException(
                "Год операции должен быть в диапазоне от 2000 до 2100.",
                nameof(model));
        }

        if (model.Lines is null || model.Lines.Count == 0)
        {
            throw new ArgumentException("Добавьте хотя бы одну строку.", nameof(model));
        }

        if (model.Lines.Count > 100)
        {
            throw new ArgumentException(
                "В одном вводе может быть не более 100 строк.",
                nameof(model));
        }

        var lineIds = new HashSet<int>();
        foreach (var line in model.Lines)
        {
            if (line.Id is int lineId && (lineId <= 0 || !lineIds.Add(lineId)))
            {
                throw new ArgumentException(
                    "Идентификатор строки указан неверно.",
                    nameof(model));
            }

            ValidateAmount(line.Amount);
        }
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0 || amount > MaxAmount)
        {
            throw new ArgumentException(
                "Сумма должна быть больше нуля и не превышать 999 999 999 999,99 ₽.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException(
                "Сумма может содержать не более двух знаков после запятой.");
        }
    }

}
