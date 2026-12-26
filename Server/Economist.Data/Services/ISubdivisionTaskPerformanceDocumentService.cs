using Economist.Data.Models;

namespace Economist.Data.Services;

public interface ISubdivisionTaskPerformanceDocumentService
{
    Task<IReadOnlyList<SubdivisionTaskPerformanceDocumentDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<SubdivisionTaskPerformanceDocumentDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SubdivisionDto>> GetRecentSubdivisionsAsync(
        int limit = 5,
        CancellationToken cancellationToken = default);

    Task<SubdivisionTaskPerformanceDocumentDto> CreateAsync(
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<SubdivisionTaskPerformanceDocumentDto?> UpdateAsync(
        int id,
        SaveSubdivisionTaskPerformanceDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
