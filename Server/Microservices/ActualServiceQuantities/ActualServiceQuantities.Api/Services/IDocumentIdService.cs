using ActualServiceQuantities.DataAccess.Entities;

namespace ActualServiceQuantities.Api.Services;

public interface IDocumentIdService
{
    Task<ulong> CreateDocumentIdAsync(
        DocumentType documentType,
        CancellationToken cancellationToken = default);

    DocumentType GetDocumentType(ulong documentId);

    ulong GetLocalId(ulong documentId);
}
