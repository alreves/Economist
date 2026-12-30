using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationWorkspaceService
    : IServiceCostCalculationWorkspaceService
{
    private readonly IServiceCostCalculationDocumentService _documentService;

    public ServiceCostCalculationWorkspaceService(
        IServiceCostCalculationDocumentService documentService)
    {
        _documentService = documentService;
    }

    public async Task<ServiceCostCalculationsWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default) =>
        new()
        {
            Document = await _documentService.GetByMonthAsync(
                year,
                month,
                cancellationToken)
        };

    public async Task<ServiceCostCalculationDocumentFormDto?> GetFormAsync(
        ulong? id,
        DateOnly? periodMonth,
        CancellationToken cancellationToken = default)
    {
        if (id is not null)
        {
            var details = await _documentService.GetByIdAsync(id.Value, cancellationToken);
            if (details is null)
            {
                return null;
            }

            var stages = await _documentService.GetExecutionStagesAsync(
                id.Value,
                cancellationToken);

            return new ServiceCostCalculationDocumentFormDto
            {
                Id = details.Id,
                DocumentNumber = details.DocumentNumber,
                PeriodMonth = details.PeriodMonth,
                CreatedBy = details.CreatedBy,
                UpdatedBy = details.UpdatedBy,
                StatusId = details.StatusId,
                StatusName = details.StatusName,
                ExecutionStages = stages
            };
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new ServiceCostCalculationDocumentFormDto
        {
            PeriodMonth = periodMonth
                ?? new DateOnly(today.Year, today.Month, 1),
            StatusId = (int)ServiceCostCalculationStatus.New,
            StatusName = ServiceCostCalculationStatusCatalog.GetName(
                ServiceCostCalculationStatus.New)
        };
    }
}
