using Economist.Documents;
using Organization.Api.Models;
using Organization.DataAccess;
using Organization.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Organization.Api.Services;

public class SubdivisionCharacteristicDocumentService
    : ISubdivisionCharacteristicDocumentService
{
    private const decimal MaxAbsoluteValue = 99999999999999999999.99999999m;
    private const int MinimumDateYear = 1900;
    private const int MaximumDateYear = 2200;

    private readonly OrganizationDbContext _dbContext;
    private readonly IDocumentIdService _documentIdService;
    private readonly IDocumentNumberService _documentNumberService;

    public SubdivisionCharacteristicDocumentService(
        OrganizationDbContext dbContext,
        IDocumentIdService? documentIdService = null,
        IDocumentNumberService? documentNumberService = null)
    {
        _dbContext = dbContext;
        _documentIdService = documentIdService ?? new DocumentIdService(dbContext);
        _documentNumberService = documentNumberService ?? new DocumentNumberService(dbContext);
    }

    public async Task<IReadOnlyList<SubdivisionCharacteristicDocumentDto>> GetAllAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new ArgumentException(
                "Начальная дата не может быть позже конечной даты.");
        }

        var query = DetailsQuery();

        if (fromDate is DateOnly from)
        {
            query = query.Where(x => x.EffectiveDate >= from);
        }

        if (toDate is DateOnly to)
        {
            query = query.Where(x => x.EffectiveDate <= to);
        }

        if (subdivisionId is int subdivision)
        {
            query = query.Where(x => x.Lines.Any(line => line.SubdivisionId == subdivision));
        }

        if (characteristicId is int characteristic)
        {
            query = query.Where(x => x.Lines.Any(line => line.CharacteristicId == characteristic));
        }

        var documents = await query
            .OrderByDescending(x => x.EffectiveDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        return documents.Select(MapToDto).ToList();
    }

    public async Task<SubdivisionCharacteristicDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await DetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return document is null ? null : MapToDto(document);
    }

    public async Task<IReadOnlyList<SubdivisionCharacteristicDocumentListItemDto>> GetListAsync(
        int? subdivisionId = null,
        int? characteristicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new ArgumentException(
                "Начальная дата не может быть позже конечной даты.");
        }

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

        var query = _dbContext.SubdivisionCharacteristicDocuments.AsNoTracking().AsQueryable();
        if (fromDate is DateOnly from)
        {
            query = query.Where(x => x.EffectiveDate >= from);
        }

        if (toDate is DateOnly to)
        {
            query = query.Where(x => x.EffectiveDate <= to);
        }

        if (subdivisionId is int subdivision)
        {
            query = query.Where(x => x.Lines.Any(line => line.SubdivisionId == subdivision));
        }

        if (characteristicId is int characteristic)
        {
            query = query.Where(x => x.Lines.Any(line => line.CharacteristicId == characteristic));
        }

        var ordered = sortBy switch
        {
            DocumentListSortField.Number => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.DocumentNumber)
                : query.OrderByDescending(x => x.DocumentNumber),
            DocumentListSortField.Date => sortDirection == DocumentSortDirection.Ascending
                ? query.OrderBy(x => x.EffectiveDate)
                : query.OrderByDescending(x => x.EffectiveDate),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
        var orderedWithTieBreaker = sortDirection == DocumentSortDirection.Ascending
            ? ordered.ThenBy(x => x.Id)
            : ordered.ThenByDescending(x => x.Id);
        return await orderedWithTieBreaker
            .Select(x => new SubdivisionCharacteristicDocumentListItemDto
            {
                Id = x.Id,
                EffectiveDate = x.EffectiveDate,
                DocumentNumber = x.DocumentNumber,
                DocumentNumberYear = x.DocumentNumberYear
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SubdivisionCharacteristicDocumentDto> CreateAsync(
        SaveSubdivisionCharacteristicDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null)
    {
        ValidateModel(model);

        var subdivisions = await ResolveSubdivisionsAsync(model.Lines, cancellationToken);
        var characteristics = await ResolveCharacteristicsAsync(model.Lines, cancellationToken);
        await EnsureNoRegisterConflictsAsync(model, null, cancellationToken);
        var documentId = await _documentIdService.CreateDocumentIdAsync(
            DocumentType.SubdivisionCharacteristicDocument,
            cancellationToken);
        var documentNumber = await _documentNumberService.CreateDocumentNumberAsync(
            documentId,
            DocumentType.SubdivisionCharacteristicDocument,
            cancellationToken: cancellationToken);
        var now = DateTime.UtcNow;

        var document = new SubdivisionCharacteristicDocument
        {
            Id = documentId,
            EffectiveDate = model.EffectiveDate,
            DocumentNumber = documentNumber.Number,
            DocumentNumberYear = documentNumber.Year,
            CreatedAt = now,
            CreatedBy = NormalizeActor(createdBy)
        };

        foreach (var lineModel in model.Lines)
        {
            var subdivision = subdivisions[lineModel.SubdivisionId];
            var characteristic = characteristics[lineModel.CharacteristicId];
            var line = new SubdivisionCharacteristicDocumentLine
            {
                SubdivisionId = subdivision.Id,
                Subdivision = subdivision,
                CharacteristicId = characteristic.Id,
                Characteristic = characteristic,
                Value = lineModel.Value
            };
            line.RegisterEntry = CreateRegisterEntry(
                subdivision,
                characteristic,
                document.EffectiveDate,
                line.Value,
                now);
            document.Lines.Add(line);
        }

        _dbContext.SubdivisionCharacteristicDocuments.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(document);
    }

    public async Task<SubdivisionCharacteristicDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionCharacteristicDocumentDto model,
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

        var requestedIds = model.Lines
            .Where(x => x.Id is not null)
            .Select(x => x.Id!.Value)
            .ToHashSet();
        var requestedIdCount = model.Lines.Count(x => x.Id is not null);

        if (requestedIds.Count != requestedIdCount)
        {
            throw new ArgumentException(
                "Одна и та же строка указана в документе несколько раз.",
                nameof(model));
        }

        var existingById = document.Lines.ToDictionary(x => x.Id);

        if (requestedIds.Any(lineId => !existingById.ContainsKey(lineId)))
        {
            throw new ArgumentException(
                "Одна из строк не относится к этому документу.",
                nameof(model));
        }

        var subdivisions = await ResolveSubdivisionsAsync(model.Lines, cancellationToken);
        var characteristics = await ResolveCharacteristicsAsync(model.Lines, cancellationToken);
        await EnsureNoRegisterConflictsAsync(model, document.Lines.Select(x => x.Id), cancellationToken);
        var now = DateTime.UtcNow;

        var linesToRemove = document.Lines
            .Where(x => !requestedIds.Contains(x.Id))
            .ToList();

        foreach (var line in linesToRemove)
        {
            if (line.RegisterEntry is not null)
            {
                _dbContext.SubdivisionCharacteristicRegisterEntries.Remove(line.RegisterEntry);
            }

            document.Lines.Remove(line);
            _dbContext.SubdivisionCharacteristicDocumentLines.Remove(line);
        }

        document.EffectiveDate = model.EffectiveDate;
        document.UpdatedAt = now;
        document.UpdatedBy = NormalizeActor(updatedBy);

        foreach (var lineModel in model.Lines)
        {
            var subdivision = subdivisions[lineModel.SubdivisionId];
            var characteristic = characteristics[lineModel.CharacteristicId];

            SubdivisionCharacteristicDocumentLine line;
            if (lineModel.Id is int lineId)
            {
                line = existingById[lineId];
                line.SubdivisionId = subdivision.Id;
                line.Subdivision = subdivision;
                line.CharacteristicId = characteristic.Id;
                line.Characteristic = characteristic;
                line.Value = lineModel.Value;
            }
            else
            {
                line = new SubdivisionCharacteristicDocumentLine
                {
                    DocumentId = document.Id,
                    Document = document,
                    SubdivisionId = subdivision.Id,
                    Subdivision = subdivision,
                    CharacteristicId = characteristic.Id,
                    Characteristic = characteristic,
                    Value = lineModel.Value
                };
                document.Lines.Add(line);
                _dbContext.SubdivisionCharacteristicDocumentLines.Add(line);
            }

            if (line.RegisterEntry is null)
            {
                line.RegisterEntry = CreateRegisterEntry(
                    subdivision,
                    characteristic,
                    document.EffectiveDate,
                    line.Value,
                    now);
                _dbContext.SubdivisionCharacteristicRegisterEntries.Add(line.RegisterEntry);
            }
            else
            {
                line.RegisterEntry.SubdivisionId = subdivision.Id;
                line.RegisterEntry.Subdivision = subdivision;
                line.RegisterEntry.CharacteristicId = characteristic.Id;
                line.RegisterEntry.Characteristic = characteristic;
                line.RegisterEntry.Unit = characteristic.Unit;
                line.RegisterEntry.EffectiveDate = document.EffectiveDate;
                line.RegisterEntry.Value = line.Value;
                line.RegisterEntry.UpdatedAt = now;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(document);
    }

    public async Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var document = await TrackedDetailsQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (document is null)
        {
            return false;
        }

        foreach (var line in document.Lines)
        {
            if (line.RegisterEntry is not null)
            {
                _dbContext.SubdivisionCharacteristicRegisterEntries.Remove(line.RegisterEntry);
            }

            _dbContext.SubdivisionCharacteristicDocumentLines.Remove(line);
        }

        _dbContext.SubdivisionCharacteristicDocuments.Remove(document);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private IQueryable<SubdivisionCharacteristicDocument> DetailsQuery()
    {
        return _dbContext.SubdivisionCharacteristicDocuments
            .AsNoTracking()
            .Include(x => x.Lines)
            .ThenInclude(x => x.Subdivision)
            .Include(x => x.Lines)
            .ThenInclude(x => x.Characteristic);
    }

    private IQueryable<SubdivisionCharacteristicDocument> TrackedDetailsQuery()
    {
        return _dbContext.SubdivisionCharacteristicDocuments
            .Include(x => x.Lines)
            .ThenInclude(x => x.Subdivision)
            .Include(x => x.Lines)
            .ThenInclude(x => x.Characteristic)
            .Include(x => x.Lines)
            .ThenInclude(x => x.RegisterEntry);
    }

    private async Task<Dictionary<int, Subdivision>> ResolveSubdivisionsAsync(
        IEnumerable<SaveSubdivisionCharacteristicDocumentLineDto> lines,
        CancellationToken cancellationToken)
    {
        var ids = lines.Select(x => x.SubdivisionId).Distinct().ToList();
        var subdivisions = await _dbContext.Subdivisions
            .Where(x => ids.Contains(x.Id) && !x.IsFolder)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (subdivisions.Count != ids.Count)
        {
            throw new ArgumentException("Одно или несколько подразделений не найдены.", nameof(lines));
        }

        return subdivisions;
    }

    private async Task<Dictionary<int, SubdivisionCharacteristic>> ResolveCharacteristicsAsync(
        IEnumerable<SaveSubdivisionCharacteristicDocumentLineDto> lines,
        CancellationToken cancellationToken)
    {
        var ids = lines.Select(x => x.CharacteristicId).Distinct().ToList();
        var characteristics = await _dbContext.SubdivisionCharacteristics
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        if (characteristics.Count != ids.Count)
        {
            throw new ArgumentException("Одна или несколько характеристик не найдены.", nameof(lines));
        }

        return characteristics;
    }

    private async Task EnsureNoRegisterConflictsAsync(
        SaveSubdivisionCharacteristicDocumentDto model,
        IEnumerable<int>? excludedLineIds,
        CancellationToken cancellationToken)
    {
        var excludedIds = excludedLineIds?.ToHashSet() ?? [];
        var requestedPairs = model.Lines
            .Select(x => (x.SubdivisionId, x.CharacteristicId))
            .ToHashSet();
        var subdivisionIds = requestedPairs.Select(x => x.SubdivisionId).Distinct().ToList();
        var characteristicIds = requestedPairs
            .Select(x => x.CharacteristicId)
            .Distinct()
            .ToList();

        var existingEntries = await _dbContext.SubdivisionCharacteristicRegisterEntries
            .AsNoTracking()
            .Where(x => x.EffectiveDate == model.EffectiveDate
                && subdivisionIds.Contains(x.SubdivisionId)
                && characteristicIds.Contains(x.CharacteristicId))
            .Select(x => new { x.DocumentLineId, x.SubdivisionId, x.CharacteristicId })
            .ToListAsync(cancellationToken);

        var hasConflict = existingEntries.Any(x =>
            !excludedIds.Contains(x.DocumentLineId)
            && requestedPairs.Contains((x.SubdivisionId, x.CharacteristicId)));

        if (hasConflict)
        {
            throw new InvalidOperationException(
                "На выбранную дату значение этой характеристики для подразделения уже указано в другом документе.");
        }
    }

    private static void ValidateModel(SaveSubdivisionCharacteristicDocumentDto model)
    {
        if (model.EffectiveDate.Year is < MinimumDateYear or > MaximumDateYear)
        {
            throw new ArgumentException(
                $"Дата документа должна быть в диапазоне от {MinimumDateYear} до {MaximumDateYear} года.",
                nameof(model));
        }

        if (model.Lines is null || model.Lines.Count == 0)
        {
            throw new ArgumentException("Добавьте хотя бы одну строку.", nameof(model));
        }

        if (model.Lines.Count > 100)
        {
            throw new ArgumentException(
                "В одном документе может быть не более 100 строк.",
                nameof(model));
        }

        var pairs = new HashSet<(int SubdivisionId, int CharacteristicId)>();
        foreach (var line in model.Lines)
        {
            if (line.SubdivisionId <= 0)
            {
                throw new ArgumentException("Выберите подразделение.", nameof(model));
            }

            if (line.CharacteristicId <= 0)
            {
                throw new ArgumentException("Выберите характеристику.", nameof(model));
            }

            if (line.Value > MaxAbsoluteValue || line.Value < -MaxAbsoluteValue)
            {
                throw new ArgumentException(
                    "Значение выходит за допустимый числовой диапазон.",
                    nameof(model));
            }

            if (decimal.Round(line.Value, 8) != line.Value)
            {
                throw new ArgumentException(
                    "Значение может содержать не более восьми знаков после запятой.",
                    nameof(model));
            }

            if (!pairs.Add((line.SubdivisionId, line.CharacteristicId)))
            {
                throw new ArgumentException(
                    "В документе есть повторяющаяся пара «подразделение — характеристика».",
                    nameof(model));
            }
        }
    }

    private static SubdivisionCharacteristicRegisterEntry CreateRegisterEntry(
        Subdivision subdivision,
        SubdivisionCharacteristic characteristic,
        DateOnly effectiveDate,
        decimal value,
        DateTime now)
    {
        return new SubdivisionCharacteristicRegisterEntry
        {
            SubdivisionId = subdivision.Id,
            Subdivision = subdivision,
            CharacteristicId = characteristic.Id,
            Characteristic = characteristic,
            Unit = characteristic.Unit,
            EffectiveDate = effectiveDate,
            Value = value,
            CreatedAt = now
        };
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

    private static SubdivisionCharacteristicDocumentDto MapToDto(
        SubdivisionCharacteristicDocument document) => new()
    {
        Id = document.Id,
        EffectiveDate = document.EffectiveDate,
        DocumentNumber = document.DocumentNumber,
        DocumentNumberYear = document.DocumentNumberYear,
        Lines = document.Lines
            .OrderBy(x => x.Subdivision.Name)
            .ThenBy(x => x.Characteristic.Name)
            .Select(x => new SubdivisionCharacteristicDocumentLineDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.Subdivision.Name,
                CharacteristicId = x.CharacteristicId,
                CharacteristicName = x.Characteristic.Name,
                Unit = x.Characteristic.Unit,
                Value = x.Value
            })
            .ToList(),
        CreatedAt = document.CreatedAt,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt,
        UpdatedBy = document.UpdatedBy
    };
}
