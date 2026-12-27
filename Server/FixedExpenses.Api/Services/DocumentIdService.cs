using FixedExpenses.DataAccess;
using FixedExpenses.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace FixedExpenses.Api.Services;

public sealed class DocumentIdService : IDocumentIdService
{
    private const int TypeBitCount = 10;
    private const int TypeShift = 64 - TypeBitCount;
    private const ulong TypeMask = (1UL << TypeBitCount) - 1;
    private const ulong LocalIdMask = (1UL << TypeShift) - 1;
    private const int MaxAllocationAttempts = 20;
    private readonly FixedExpensesDbContext _dbContext;

    public DocumentIdService(FixedExpensesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ulong> CreateDocumentIdAsync(
        DocumentType documentType,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(documentType))
        {
            throw new ArgumentException("Тип документа указан неверно.", nameof(documentType));
        }

        for (var attempt = 1; attempt <= MaxAllocationAttempts; attempt += 1)
        {
            var sequence = await _dbContext.DocumentIdSequences.FirstOrDefaultAsync(
                x => x.DocumentType == documentType,
                cancellationToken);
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
                if (sequence.LastValue is <= 0 or > LocalIdMask)
                {
                    throw new InvalidOperationException("Исчерпан диапазон идентификаторов документов.");
                }

                return ((ulong)documentType << TypeShift) | sequence.LastValue;
            }
            catch (DbUpdateException) when (attempt < MaxAllocationAttempts)
            {
                _dbContext.Entry(sequence).State = EntityState.Detached;
            }
        }

        throw new InvalidOperationException("Не удалось выделить идентификатор документа.");
    }

    public DocumentType GetDocumentType(ulong documentId)
    {
        if (documentId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(documentId));
        }

        var typeValue = (int)((documentId >> TypeShift) & TypeMask);
        if (!Enum.IsDefined(typeof(DocumentType), typeValue))
        {
            throw new ArgumentException("Неизвестный тип документа.", nameof(documentId));
        }

        return (DocumentType)typeValue;
    }

    public ulong GetLocalId(ulong documentId)
    {
        GetDocumentType(documentId);
        var localId = documentId & LocalIdMask;
        return localId > 0
            ? localId
            : throw new ArgumentException("Идентификатор не содержит локального номера.", nameof(documentId));
    }
}
