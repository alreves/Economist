using ServiceProvision.Api.Models;
using ServiceProvision.DataAccess.Entities;

namespace ServiceProvision.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
