using Economist.Documents;
using ServiceProvision.Api.Models;

namespace ServiceProvision.Api.Services;

public interface ISubdivisionServiceProvisionWorkspaceService
{
    Task<SubdivisionServiceProvisionWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<SubdivisionServiceProvisionWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<SubdivisionServiceProvisionDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default);
}
