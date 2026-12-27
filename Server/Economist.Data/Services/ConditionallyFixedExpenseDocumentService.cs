using Economist.Data.Models;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Services;

public class ConditionallyFixedExpenseDocumentService
    : IConditionallyFixedExpenseDocumentService
{
    private const decimal MaxTotalAmount = 999_999_999_999.99m;

    private readonly EconomistDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;

    public ConditionallyFixedExpenseDocumentService(
        EconomistDbContext dbContext,
        IDocumentIdService? documentIdService = null,
        IDocumentNumberService? documentNumberService = null)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService ?? new DocumentIdService(dbContext);
        _documentNumberService = documentNumberService ?? new DocumentNumberService(dbContext);
    }

    public async Task<IReadOnlyList<ConditionallyFixedExpenseDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        ValidateMonth(year, month);
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);

        var documents = await DetailsQuery()
            .Where(x => x.OperationDate >= start && x.OperationDate < end)
            .OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return documents.Select(MapToDto).ToList();
    }

    public async Task<ConditionallyFixedExpenseDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return document is null ? null : MapToDto(document);
    }

    public async Task<ConditionallyFixedExpenseDocumentDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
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
            cancellationToken: cancellationToken);
        var now = DateTime.UtcNow;
        var document = new ConditionallyFixedExpenseDocument
        {
            Id = documentId,
            OperationDate = model.OperationDate,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            ArticleId = article.Id,
            Article = article,
            CharacteristicId = characteristic.Id,
            Characteristic = characteristic,
            TotalAmount = model.TotalAmount,
            CreatedAt = now,
            CreatedBy = NormalizeActor(createdBy)
        };

        foreach (var share in shares)
        {
            AddAllocation(
                document,
                subdivisions[share.SubdivisionId],
                article,
                share,
                now);
        }

        _dbContext.ConditionallyFixedExpenseDocuments.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(document);
    }

    public async Task<ConditionallyFixedExpenseDocumentDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        ValidateModel(model);
        var document = await TrackedDetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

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

        foreach (var allocation in document.Allocations.ToList())
        {
            if (allocation.RegisterEntry is not null)
            {
                _dbContext.IncomeExpensesRegisterEntries.Remove(allocation.RegisterEntry);
            }

            document.Allocations.Remove(allocation);
            _dbContext.ConditionallyFixedExpenseAllocations.Remove(allocation);
        }

        document.OperationDate = model.OperationDate;
        document.ArticleId = article.Id;
        document.Article = article;
        document.CharacteristicId = characteristic.Id;
        document.Characteristic = characteristic;
        document.TotalAmount = model.TotalAmount;
        document.UpdatedAt = now;
        document.UpdatedBy = NormalizeActor(updatedBy);

        foreach (var share in shares)
        {
            AddAllocation(
                document,
                subdivisions[share.SubdivisionId],
                article,
                share,
                now);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(document);
    }

    public async Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await TrackedDetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (document is null)
        {
            return false;
        }

        foreach (var allocation in document.Allocations)
        {
            if (allocation.RegisterEntry is not null)
            {
                _dbContext.IncomeExpensesRegisterEntries.Remove(allocation.RegisterEntry);
            }

            _dbContext.ConditionallyFixedExpenseAllocations.Remove(allocation);
        }

        _dbContext.ConditionallyFixedExpenseDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private IQueryable<ConditionallyFixedExpenseDocument> DetailsQuery()
    {
        return _dbContext.ConditionallyFixedExpenseDocuments
            .AsNoTracking()
            .Include(x => x.Article)
            .Include(x => x.Characteristic)
            .Include(x => x.Allocations)
            .ThenInclude(x => x.Subdivision);
    }

    private IQueryable<ConditionallyFixedExpenseDocument> TrackedDetailsQuery()
    {
        return _dbContext.ConditionallyFixedExpenseDocuments
            .Include(x => x.Article)
            .Include(x => x.Characteristic)
            .Include(x => x.Allocations)
            .ThenInclude(x => x.Subdivision)
            .Include(x => x.Allocations)
            .ThenInclude(x => x.RegisterEntry);
    }

    private async Task<IncomeExpensesItem> ResolveArticleAsync(
        int articleId,
        CancellationToken cancellationToken)
    {
        var article = await _dbContext.IncomeExpensesItems
            .FirstOrDefaultAsync(x => x.Id == articleId, cancellationToken);

        if (article is null)
        {
            throw new ArgumentException("Статья расходов не найдена.", nameof(articleId));
        }

        if (article.IsFolder || article.TypeId != IncomeExpensesTypes.Expenses)
        {
            throw new ArgumentException(
                "Для условно-постоянного расхода нужна статья типа «Расход».",
                nameof(articleId));
        }

        return article;
    }

    private async Task<SubdivisionCharacteristic> ResolveCharacteristicAsync(
        int characteristicId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.SubdivisionCharacteristics
            .FirstOrDefaultAsync(x => x.Id == characteristicId, cancellationToken)
            ?? throw new ArgumentException(
                "Характеристика для распределения не найдена.",
                nameof(characteristicId));
    }

    private async Task<Dictionary<int, Subdivision>> ResolveSubdivisionsAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken)
    {
        var ids = model.SubdivisionIds.Distinct().ToList();
        var subdivisions = await _dbContext.Subdivisions
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (subdivisions.Count != ids.Count)
        {
            throw new ArgumentException(
                "Одно или несколько подразделений не найдены.",
                nameof(model));
        }

        return subdivisions;
    }

    private async Task<Dictionary<int, decimal>> ResolveCharacteristicValuesAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        Dictionary<int, Subdivision> subdivisions,
        CancellationToken cancellationToken)
    {
        var subdivisionIds = model.SubdivisionIds;
        var entries = await _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .Where(x => x.CharacteristicId == model.CharacteristicId
                && subdivisionIds.Contains(x.SubdivisionId)
                && x.EffectiveDate <= model.OperationDate)
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        var latestBySubdivision = entries
            .GroupBy(x => x.SubdivisionId)
            .ToDictionary(group => group.Key, group => group.First().Value);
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
        SaveConditionallyFixedExpenseDocumentDto model,
        Dictionary<int, decimal> characteristicValues)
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

    private void AddAllocation(
        ConditionallyFixedExpenseDocument document,
        Subdivision subdivision,
        IncomeExpensesItem article,
        AllocationShare share,
        DateTime now)
    {
        var allocation = new ConditionallyFixedExpenseAllocation
        {
            DocumentId = document.Id,
            Document = document,
            SubdivisionId = subdivision.Id,
            Subdivision = subdivision,
            CharacteristicValue = share.CharacteristicValue,
            Amount = share.Cents / 100m
        };
        allocation.RegisterEntry = new IncomeExpensesRegisterEntry
        {
            DocumentType = DocumentType.ConditionallyFixedExpense,
            ConditionallyFixedExpenseAllocation = allocation,
            SubdivisionId = subdivision.Id,
            Subdivision = subdivision,
            ArticleId = article.Id,
            Article = article,
            TypeId = IncomeExpensesTypes.Expenses,
            OperationDate = document.OperationDate,
            Amount = allocation.Amount,
            CreatedAt = now
        };
        document.Allocations.Add(allocation);
        _dbContext.IncomeExpensesRegisterEntries.Add(allocation.RegisterEntry);
    }

    private static void ValidateModel(SaveConditionallyFixedExpenseDocumentDto model)
    {
        ValidateMonth(model.OperationDate.Year, model.OperationDate.Month);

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

    private static void ValidateMonth(int year, int month)
    {
        if (year is < 2000 or > 2100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(year),
                "Год должен быть в диапазоне от 2000 до 2100.");
        }

        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(month),
                "Месяц должен быть в диапазоне от 1 до 12.");
        }
    }

    private static string? NormalizeActor(string? actor)
    {
        if (string.IsNullOrWhiteSpace(actor))
        {
            return null;
        }

        var trimmed = actor.Trim();
        return trimmed.Length <= 200 ? trimmed : trimmed[..200];
    }

    private static ConditionallyFixedExpenseDocumentDto MapToDto(
        ConditionallyFixedExpenseDocument document) => new()
    {
        Id = document.Id,
        OperationDate = document.OperationDate,
        DocumentNumber = document.DocumentNumber,
        DocumentNumberYear = document.DocumentNumberYear,
        ArticleId = document.ArticleId,
        ArticleName = document.Article.Name,
        CharacteristicId = document.CharacteristicId,
        CharacteristicName = document.Characteristic.Name,
        CharacteristicUnit = document.Characteristic.Unit,
        TotalAmount = document.TotalAmount,
        Allocations = document.Allocations
            .OrderBy(x => x.Subdivision.Name)
            .Select(x => new ConditionallyFixedExpenseAllocationDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.Subdivision.Name,
                CharacteristicValue = x.CharacteristicValue,
                Amount = x.Amount
            })
            .ToList(),
        CreatedAt = document.CreatedAt,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt,
        UpdatedBy = document.UpdatedBy
    };

    private sealed class AllocationShare
    {
        public int SubdivisionId { get; init; }

        public decimal CharacteristicValue { get; init; }

        public int Index { get; init; }

        public long Cents { get; set; }

        public decimal Fraction { get; init; }
    }
}
