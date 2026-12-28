using Organization.Api.Models;
using Economist.Documents;
using Organization.DataAccess.Entities;

namespace Organization.Api.Services;

public interface IDocumentNumberService
{
    string GetPrefix(
        DocumentType documentType,
        IncomeExpensesTypes? incomeExpensesType = null);

    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        IncomeExpensesTypes? incomeExpensesType = null,
        CancellationToken cancellationToken = default);
}
