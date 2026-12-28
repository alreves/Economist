using Economist.Documents;

namespace ServiceCostCalculations.Api.Services;

public interface IDocumentIdService
{
    Task<ulong> CreateDocumentIdAsync(
        DocumentType documentType,
        CancellationToken cancellationToken = default);

    DocumentType GetDocumentType(ulong documentId);

    ulong GetLocalId(ulong documentId);
}
