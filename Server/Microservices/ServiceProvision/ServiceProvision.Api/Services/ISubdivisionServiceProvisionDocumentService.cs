using Economist.Documents;
using ServiceProvision.Api.Models;

namespace ServiceProvision.Api.Services;

public interface ISubdivisionServiceProvisionDocumentService
{
    Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionServiceProvisionDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionServiceProvisionDocumentListItemDto>> GetListByMonthAsync(
        int year,
        int month,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionServiceProvisionDocumentListItemDto>> GetListByPeriodAsync(
        DateOnly from,
        DateOnly to,
        DocumentListSortField sortBy = DocumentListSortField.Date,
        DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        CancellationToken cancellationToken = default);

    Task<SubdivisionServiceProvisionDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<SubdivisionServiceProvisionDocumentDto?> GetDetailsByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionDto>> GetRecentSubdivisionsAsync(
        int limit = 5,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceProvisionDistributionMethodDto>> GetDistributionMethodsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceProvisionMonthDistributionMethodDto>>
        GetMonthDistributionMethodsAsync(
            int year,
            int month,
            CancellationToken cancellationToken = default);

    Task<SubdivisionServiceProvisionDocumentDto> CreateAsync(
        SaveSubdivisionServiceProvisionDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<SubdivisionServiceProvisionDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionServiceProvisionDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default);
}
