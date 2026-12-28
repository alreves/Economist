using TaskPerformance.Api.Models;

namespace TaskPerformance.Api.Services;

public interface ISubdivisionTaskPerformanceDocumentService
{
    Task<IReadOnlyList<SubdivisionTaskPerformanceDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionTaskPerformanceDocumentListItemDto>> GetListByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<SubdivisionTaskPerformanceDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<SubdivisionTaskPerformanceDocumentDto?> GetDetailsByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionDto>> GetRecentSubdivisionsAsync(
        int limit = 5,
        CancellationToken cancellationToken = default);

    Task<SubdivisionTaskPerformanceDocumentDto> CreateAsync(
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<SubdivisionTaskPerformanceDocumentDto?> UpdateAsync(
        ulong id,
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(ulong id, CancellationToken cancellationToken = default);
}
