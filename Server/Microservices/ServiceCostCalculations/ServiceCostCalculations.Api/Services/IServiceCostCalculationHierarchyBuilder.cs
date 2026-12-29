using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public interface IServiceCostCalculationHierarchyBuilder
{
    Task BuildAsync(
        ServiceCostCalculationDocument document,
        CancellationToken cancellationToken = default);
}
