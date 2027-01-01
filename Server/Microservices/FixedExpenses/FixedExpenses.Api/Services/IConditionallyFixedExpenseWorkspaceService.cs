using Economist.Documents;
using FixedExpenses.Api.Models;

namespace FixedExpenses.Api.Services;

public interface IConditionallyFixedExpenseWorkspaceService
{
    Task<ConditionallyFixedExpenseWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ConditionallyFixedExpenseWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ConditionallyFixedExpenseDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? operationDate,
        CancellationToken cancellationToken = default);
}
