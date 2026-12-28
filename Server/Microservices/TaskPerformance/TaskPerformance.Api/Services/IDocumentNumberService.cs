using TaskPerformance.Api.Models;
using TaskPerformance.DataAccess.Entities;

namespace TaskPerformance.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
