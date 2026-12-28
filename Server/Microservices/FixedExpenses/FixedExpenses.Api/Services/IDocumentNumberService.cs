using FixedExpenses.Api.Models;
using Economist.Documents;

namespace FixedExpenses.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
