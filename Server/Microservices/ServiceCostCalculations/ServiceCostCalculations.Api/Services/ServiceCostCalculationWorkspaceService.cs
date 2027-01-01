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
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        if ((year.HasValue && year.Value is < 2000 or > 2100)
            || (month.HasValue && month.Value is < 1 or > 12))
        {
            throw new ArgumentException("Некорректный период.");
        }

        var requestedPeriod = year.HasValue && month.HasValue
            ? new DateOnly(year.Value, month.Value, 1)
            : await _documentService.GetLatestPeriodMonthAsync(cancellationToken)
                ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        return new ServiceCostCalculationsWorkspaceDto
        {
            Year = requestedPeriod.Year,
            Month = requestedPeriod.Month,
            PeriodFrom = requestedPeriod,
            PeriodTo = requestedPeriod.AddMonths(1).AddDays(-1),
            Document = await _documentService.GetByMonthAsync(
                requestedPeriod.Year,
                requestedPeriod.Month,
                cancellationToken)
        };
    }

    public async Task<ServiceCostCalculationsWorkspaceDto> GetByPeriodAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default,
        int? page = null,
        int? pageSize = null)
    {
        var periodFrom = from;
        var periodTo = to;
        var result = await _documentService.GetPageByPeriodAsync(
            periodFrom,
            periodTo,
            cancellationToken,
            page,
            pageSize);
        var documents = result.Items;
        return new ServiceCostCalculationsWorkspaceDto
        {
            Year = periodFrom.Year,
            Month = periodFrom.Month,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Pagination = result.Pagination,
            Document = documents.Count == 1 ? documents[0] : null,
            Documents = documents
        };
    }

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
