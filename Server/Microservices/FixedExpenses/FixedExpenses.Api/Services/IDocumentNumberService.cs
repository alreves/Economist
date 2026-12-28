using FixedExpenses.Api.Models;
using FixedExpenses.DataAccess.Entities;

namespace FixedExpenses.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        CancellationToken cancellationToken = default);
}
