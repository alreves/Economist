using Economist.Messaging;

namespace ServiceCostCalculations.Api.Services;

public interface IServiceCostCalculationProcessor
{
    Task ProcessAsync(
        ServiceCostCalculationRequestedEvent message,
        CancellationToken cancellationToken = default);
}
