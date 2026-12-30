using Economist.Documents;
using FixedExpenses.Api.Models;

namespace FixedExpenses.Api.Services;

public interface IConditionallyFixedExpenseWorkspaceService
{
    Task<ConditionallyFixedExpenseWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default);
}
