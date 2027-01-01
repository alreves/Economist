using Economist.Documents;
using ActualServiceQuantities.Api.Models;

namespace ActualServiceQuantities.Api.Services;

public interface IActualServiceQuantityWorkspaceService
{
    Task<ActualServiceQuantitiesWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        int? serviceParentId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ActualServiceQuantitiesWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        int? serviceParentId,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ActualServiceQuantityDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default);
}
