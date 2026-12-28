using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Services;

public sealed class DocumentIdService : IDocumentIdService
{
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
        DocumentIdCodec.EnsureDocumentType(documentType);
        var localId = await CreateLocalIdAsync(documentType, cancellationToken);
        return DocumentIdCodec.Compose(documentType, localId);
    }

    public DocumentType GetDocumentType(ulong documentId) =>
        DocumentIdCodec.GetDocumentType(documentId);

    public ulong GetLocalId(ulong documentId) =>
        DocumentIdCodec.GetLocalId(documentId);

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
                if (sequence.LastValue >= DocumentIdCodec.LocalIdMask)
                {
                    throw new InvalidOperationException(
                        "Исчерпан диапазон идентификаторов документов.");
                }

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
}
