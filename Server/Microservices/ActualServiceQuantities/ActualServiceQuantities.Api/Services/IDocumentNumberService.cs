using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.DataAccess.Entities;

namespace ActualServiceQuantities.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
