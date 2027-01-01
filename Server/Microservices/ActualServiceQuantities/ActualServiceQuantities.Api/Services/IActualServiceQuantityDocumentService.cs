using Economist.Documents;
using ActualServiceQuantities.Api.Models;

namespace ActualServiceQuantities.Api.Services;

public interface IActualServiceQuantityDocumentService
{
    Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ActualServiceQuantityDocumentListItemDto>> GetListByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ActualServiceQuantityDocumentListItemDto>> GetListByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ActualServiceQuantityDocumentListItemDto>> GetPageByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<PagedResult<ActualServiceQuantityDocumentListItemDto>> GetPageByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ActualServiceQuantityDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ActualServiceQuantityMonthTotalDto>> GetMonthTotalsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionOptionDto>> GetRecentSubdivisionsAsync(
        int limit = 5,
        CancellationToken cancellationToken = default);

    Task<ActualServiceQuantityDocumentDto> CreateAsync(
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<ActualServiceQuantityDocumentDto?> UpdateAsync(
        ulong id,
        SaveActualServiceQuantityDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default);
}
