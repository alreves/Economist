using Economist.Documents;
using FixedExpenses.Api.Models;

namespace FixedExpenses.Api.Services;

public interface IConditionallyFixedExpenseDocumentService
{
    Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ConditionallyFixedExpenseDocumentListItemDto>> GetPageByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<PagedResult<ConditionallyFixedExpenseDocumentListItemDto>> GetPageByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ConditionallyFixedExpenseDocumentDetailsDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<ConditionallyFixedExpenseDocumentDetailsDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentRequest model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<ConditionallyFixedExpenseDocumentDetailsDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentRequest model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default);
}
