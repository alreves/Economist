using Economist.Messaging;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationCalculator
    : IServiceCostCalculationCalculator
{
    public Task<IReadOnlyList<RegisterDocumentLine>> CalculateAsync(
        DateOnly periodMonth,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // TODO: implement the approved service cost calculation methodology.
        return Task.FromResult<IReadOnlyList<RegisterDocumentLine>>([]);
    }
}
