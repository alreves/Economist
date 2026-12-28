using Economist.Documents;
using IncomeExpenses.DataAccess.Entities;

namespace IncomeExpenses.Api.Services;

public interface IDocumentNumberService
{
    Task<DocumentNumberAllocation> CreateDocumentNumberAsync(
        ulong documentId,
        DocumentType documentType,
        IncomeExpensesTypes incomeExpensesType,
        CancellationToken cancellationToken = default);
}

public sealed record DocumentNumberAllocation(string Number, int Year);
