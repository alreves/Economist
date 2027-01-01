using ServiceCostCalculations.Api.Models;

namespace ServiceCostCalculations.Api.Services;

public interface IServiceCostCalculationWorkspaceService
{
    Task<ServiceCostCalculationsWorkspaceDto> GetByMonthAsync(
        int? year,
        int? month,
        CancellationToken cancellationToken = default);

    Task<ServiceCostCalculationsWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    Task<ServiceCostCalculationDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default);
}
