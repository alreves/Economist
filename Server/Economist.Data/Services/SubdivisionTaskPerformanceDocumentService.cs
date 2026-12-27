using Economist.Data.Models;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Services;

public class SubdivisionTaskPerformanceDocumentService
    : ISubdivisionTaskPerformanceDocumentService
{
    private const int MinimumYear = 2000;
    private const int MaximumYear = 2100;

    private readonly EconomistDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;

    public SubdivisionTaskPerformanceDocumentService(
        EconomistDbContext dbContext,
        IDocumentIdService? documentIdService = null,
        IDocumentNumberService? documentNumberService = null)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService ?? new DocumentIdService(dbContext);
        _documentNumberService = documentNumberService ?? new DocumentNumberService(dbContext);
    }

    public async Task<IReadOnlyList<SubdivisionTaskPerformanceDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        ValidateMonth(year, month);
        var periodMonth = new DateOnly(year, month, 1);

        var documents = await DetailsQuery()
            .Where(x => x.PeriodMonth == periodMonth)
            .OrderByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return documents.Select(MapToDto).ToList();
    }

    public async Task<SubdivisionTaskPerformanceDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return document is null ? null : MapToDto(document);
    }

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

        var executionActivity = _dbContext.SubdivisionTaskPerformanceDocuments
            .AsNoTracking()
            .Select(x => new
            {
                SubdivisionId = x.ExecutorSubdivisionId,
                ActivityAt = x.UpdatedAt ?? x.CreatedAt,
                DocumentId = x.Id
            });
        var recipientActivity = _dbContext.SubdivisionTaskPerformanceDocuments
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

        var subdivisions = await _dbContext.Subdivisions
            .AsNoTracking()
            .Where(x => recentIds.Contains(x.Id) && !x.IsFolder)
            .ToListAsync(cancellationToken);
        var subdivisionsById = subdivisions.ToDictionary(x => x.Id);

        return recentIds
            .Where(subdivisionsById.ContainsKey)
            .Select(id => MapSubdivisionToDto(subdivisionsById[id]))
            .ToList();
    }

    public async Task<SubdivisionTaskPerformanceDocumentDto> CreateAsync(
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        var periodMonth = ValidateModel(model);
        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        await EnsurePeriodIsAvailableAsync(
            model.ExecutorSubdivisionId,
            periodMonth,
            null,
            cancellationToken);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.SubdivisionTaskPerformanceDocument,
            cancellationToken);
        var documentNumber = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.SubdivisionTaskPerformanceDocument,
            cancellationToken: cancellationToken);
        var now = DateTime.UtcNow;

        var document = new SubdivisionTaskPerformanceDocument
        {
            Id = documentId,
            ExecutorSubdivisionId = model.ExecutorSubdivisionId,
            ExecutorSubdivision = subdivisions[model.ExecutorSubdivisionId],
            PeriodMonth = periodMonth,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            CreatedAt = now,
            CreatedBy = NormalizeActor(createdBy)
        };

        foreach (var subdivisionId in model.RecipientSubdivisionIds)
        {
            var subdivision = subdivisions[subdivisionId];
            document.Recipients.Add(new SubdivisionTaskPerformanceRecipient
            {
                SubdivisionId = subdivision.Id,
                Subdivision = subdivision
            });
        }

        _dbContext.SubdivisionTaskPerformanceDocuments.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(document);
    }

    public async Task<SubdivisionTaskPerformanceDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        var periodMonth = ValidateModel(model);

        var document = await TrackedDetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (document is null)
        {
            return null;
        }

        var subdivisions = await ResolveSubdivisionsAsync(model, cancellationToken);
        await EnsurePeriodIsAvailableAsync(
            model.ExecutorSubdivisionId,
            periodMonth,
            id,
            cancellationToken);
        var now = DateTime.UtcNow;
        var requestedIds = model.RecipientSubdivisionIds.ToHashSet();
        var recipientsBySubdivisionId = document.Recipients
            .ToDictionary(x => x.SubdivisionId);
        var recipientsToRemove = document.Recipients
            .Where(x => !requestedIds.Contains(x.SubdivisionId))
            .ToList();

        foreach (var recipient in recipientsToRemove)
        {
            document.Recipients.Remove(recipient);
            _dbContext.SubdivisionTaskPerformanceRecipients.Remove(recipient);
        }

        foreach (var subdivisionId in model.RecipientSubdivisionIds)
        {
            if (recipientsBySubdivisionId.ContainsKey(subdivisionId))
            {
                continue;
            }

            var subdivision = subdivisions[subdivisionId];
            var recipient = new SubdivisionTaskPerformanceRecipient
            {
                DocumentId = document.Id,
                Document = document,
                SubdivisionId = subdivision.Id,
                Subdivision = subdivision
            };
            document.Recipients.Add(recipient);
            _dbContext.SubdivisionTaskPerformanceRecipients.Add(recipient);
        }

        document.ExecutorSubdivisionId = model.ExecutorSubdivisionId;
        document.ExecutorSubdivision = subdivisions[model.ExecutorSubdivisionId];
        document.PeriodMonth = periodMonth;
        document.UpdatedAt = now;
        document.UpdatedBy = NormalizeActor(updatedBy);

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

        foreach (var recipient in document.Recipients)
        {
            _dbContext.SubdivisionTaskPerformanceRecipients.Remove(recipient);
        }

        _dbContext.SubdivisionTaskPerformanceDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private IQueryable<SubdivisionTaskPerformanceDocument> DetailsQuery()
    {
        return _dbContext.SubdivisionTaskPerformanceDocuments
            .AsNoTracking()
            .Include(x => x.ExecutorSubdivision)
            .Include(x => x.Recipients)
            .ThenInclude(x => x.Subdivision);
    }

    private IQueryable<SubdivisionTaskPerformanceDocument> TrackedDetailsQuery()
    {
        return _dbContext.SubdivisionTaskPerformanceDocuments
            .Include(x => x.ExecutorSubdivision)
            .Include(x => x.Recipients)
            .ThenInclude(x => x.Subdivision);
    }

    private async Task<Dictionary<int, Subdivision>> ResolveSubdivisionsAsync(
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken)
    {
        var ids = model.RecipientSubdivisionIds
            .Append(model.ExecutorSubdivisionId)
            .Distinct()
            .ToList();
        var subdivisions = await _dbContext.Subdivisions
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (subdivisions.Count != ids.Count)
        {
            throw new ArgumentException("Одно или несколько подразделений не найдены.", nameof(model));
        }

        return subdivisions;
    }

    private async Task EnsurePeriodIsAvailableAsync(
        int executorSubdivisionId,
        DateOnly periodMonth,
        ulong? excludedDocumentId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.SubdivisionTaskPerformanceDocuments
            .AnyAsync(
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

    private static DateOnly ValidateModel(SaveSubdivisionTaskPerformanceDocumentDto model)
    {
        ValidateMonth(model.PeriodMonth.Year, model.PeriodMonth.Month);

        if (model.ExecutorSubdivisionId <= 0)
        {
            throw new ArgumentException(
                "Выберите подразделение-исполнителя.",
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

        if (model.RecipientSubdivisionIds.Any(x => x <= 0))
        {
            throw new ArgumentException(
                "Одно из подразделений-получателей выбрано неверно.",
                nameof(model));
        }

        if (model.RecipientSubdivisionIds.Distinct().Count()
            != model.RecipientSubdivisionIds.Count)
        {
            throw new ArgumentException(
                "Подразделения-получатели не должны повторяться.",
                nameof(model));
        }

        if (model.RecipientSubdivisionIds.Contains(model.ExecutorSubdivisionId))
        {
            throw new ArgumentException(
                "Подразделение-исполнитель не может быть получателем собственных задач.",
                nameof(model));
        }

        return new DateOnly(model.PeriodMonth.Year, model.PeriodMonth.Month, 1);
    }

    private static void ValidateMonth(int year, int month)
    {
        if (year is < MinimumYear or > MaximumYear)
        {
            throw new ArgumentOutOfRangeException(
                nameof(year),
                $"Год должен быть в диапазоне от {MinimumYear} до {MaximumYear}.");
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

    private static SubdivisionTaskPerformanceDocumentDto MapToDto(
        SubdivisionTaskPerformanceDocument document) => new()
    {
        Id = document.Id,
        ExecutorSubdivisionId = document.ExecutorSubdivisionId,
        ExecutorSubdivisionName = document.ExecutorSubdivision.Name,
        PeriodMonth = document.PeriodMonth,
        DocumentNumber = document.DocumentNumber,
        DocumentNumberYear = document.DocumentNumberYear,
        Recipients = document.Recipients
            .OrderBy(x => x.Subdivision.Name)
            .Select(x => new SubdivisionTaskPerformanceRecipientDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.Subdivision.Name
            })
            .ToList(),
        CreatedAt = document.CreatedAt,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt,
        UpdatedBy = document.UpdatedBy
    };

    private static SubdivisionDto MapSubdivisionToDto(Subdivision subdivision) => new()
    {
        Id = subdivision.Id,
        Name = subdivision.Name,
        Description = subdivision.Description,
        IsFolder = subdivision.IsFolder,
        ParentId = subdivision.ParentId,
        CreatedAt = subdivision.CreatedAt,
        UpdatedAt = subdivision.UpdatedAt
    };
}
