using Economist.Data.Models;
using Economist.Documents;
using Economist.DataAccess.Entities;

namespace Economist.Data.Services;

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
