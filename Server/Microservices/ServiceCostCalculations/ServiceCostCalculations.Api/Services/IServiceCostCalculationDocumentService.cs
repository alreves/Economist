using ServiceCostCalculations.Api.Models;

namespace ServiceCostCalculations.Api.Services;

public interface IServiceCostCalculationDocumentService
{
    Task<DateOnly?> GetLatestPeriodMonthAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceCostCalculationActivityDto>> GetActivityAsync(
        int limit = 12,
        CancellationToken cancellationToken = default);

    Task<ServiceCostCalculationDocumentListItemDto?> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceCostCalculationDocumentListItemDto>> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ServiceCostCalculationDocumentListItemDto>> GetPageByPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null);

    Task<ServiceCostCalculationDocumentDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceCostCalculationExecutionStageDto>> GetExecutionStagesAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<ServiceCostCalculationDocumentDto> CreateAsync(
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null);

    Task<ServiceCostCalculationDocumentDto?> UpdateAsync(
        ulong id,
        SaveServiceCostCalculationDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null);

    Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<ServiceCostCalculationProcessingResultDto?> RequestProcessingAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<ServiceCostCalculationProcessingResultDto?> RequestCancellationAsync(
        ulong id,
        CancellationToken cancellationToken = default);
}
