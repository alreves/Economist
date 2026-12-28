using TaskPerformance.Api.Models;

namespace TaskPerformance.Api.Services;

public interface ISubdivisionTaskPerformanceWorkspaceService
{
    Task<SubdivisionTaskPerformanceWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<SubdivisionTaskPerformanceDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default);
}
