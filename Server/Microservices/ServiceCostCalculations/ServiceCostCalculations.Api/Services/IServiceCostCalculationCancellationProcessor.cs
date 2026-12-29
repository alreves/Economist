using Economist.Messaging;

namespace ServiceCostCalculations.Api.Services;

public interface IServiceCostCalculationCancellationProcessor
{
    Task CancelAsync(
        ServiceCostCalculationCancellationRequestedEvent message,
        CancellationToken cancellationToken = default);
}
