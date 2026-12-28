using Economist.Documents;
using ServiceCostCalculations.Api.Models;

namespace ServiceCostCalculations.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
