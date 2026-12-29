using Economist.Messaging;

namespace ServiceCostCalculations.Api.Services;

public interface IServiceCostCalculationCalculator
{
    Task<IReadOnlyList<RegisterDocumentLine>> CalculateAsync(
        ulong documentId,
        DateOnly periodMonth,
        CancellationToken cancellationToken = default);
}
