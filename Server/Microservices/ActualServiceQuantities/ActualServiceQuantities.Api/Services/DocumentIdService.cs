using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Services;

public sealed class DocumentIdService : IDocumentIdService
{
    public const int TypeBitCount = 10;
    public const int TypeShift = 64 - TypeBitCount;
    public const ulong TypeMask = (1UL << TypeBitCount) - 1;
    public const ulong LocalIdMask = (1UL << TypeShift) - 1;
    private const int MaxAllocationAttempts = 20;
    private readonly ActualServiceQuantitiesDbContext _dbContext;

    public DocumentIdService(ActualServiceQuantitiesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ulong> CreateDocumentIdAsync(
        DocumentType documentType,
        CancellationToken cancellationToken = default)
    {
        EnsureDocumentType(documentType);
        var localId = await CreateLocalIdAsync(documentType, cancellationToken);
        return ((ulong)documentType << TypeShift) | localId;
    }

    public DocumentType GetDocumentType(ulong documentId)
    {
        if (documentId == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(documentId),
                "Нулевой идентификатор не содержит типа документа.");
        }

        var typeValue = (int)((documentId >> TypeShift) & TypeMask);
        if (!Enum.IsDefined(typeof(DocumentType), typeValue))
        {
            throw new ArgumentException(
                "Идентификатор содержит неизвестный тип документа.",
                nameof(documentId));
        }

        return (DocumentType)typeValue;
    }

    public ulong GetLocalId(ulong documentId)
    {
        GetDocumentType(documentId);
        var localId = documentId & LocalIdMask;
        if (localId <= 0)
        {
            throw new ArgumentException(
                "Идентификатор не содержит локального номера документа.",
                nameof(documentId));
        }

        return localId;
    }

    private async Task<ulong> CreateLocalIdAsync(
        DocumentType documentType,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAllocationAttempts; attempt += 1)
        {
            var sequence = await _dbContext.DocumentIdSequences
                .FirstOrDefaultAsync(x => x.DocumentType == documentType, cancellationToken);
            if (sequence is null)
            {
                sequence = new DocumentIdSequence
                {
                    DocumentType = documentType,
                    LastValue = 1
                };
                _dbContext.DocumentIdSequences.Add(sequence);
            }
            else
            {
                sequence.LastValue += 1;
            }

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return sequence.LastValue;
            }
            catch (DbUpdateException) when (attempt < MaxAllocationAttempts)
            {
                _dbContext.Entry(sequence).State = EntityState.Detached;
            }
        }

        throw new InvalidOperationException(
            "Не удалось выделить идентификатор документа. Повторите попытку.");
    }

    private static void EnsureDocumentType(DocumentType documentType)
    {
        if (!Enum.IsDefined(documentType))
        {
            throw new ArgumentException("Тип документа указан неверно.", nameof(documentType));
        }
    }
}
