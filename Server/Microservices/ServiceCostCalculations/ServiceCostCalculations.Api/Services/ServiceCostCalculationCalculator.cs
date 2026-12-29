using Economist.Messaging;
using ServiceCostCalculations.Api.Clients;

namespace ServiceCostCalculations.Api.Services;

public sealed class ServiceCostCalculationCalculator
    : IServiceCostCalculationCalculator
{
    private readonly IActualServiceQuantityClient _actualServiceQuantityClient;

    public ServiceCostCalculationCalculator(
        IActualServiceQuantityClient actualServiceQuantityClient)
    {
        _actualServiceQuantityClient = actualServiceQuantityClient;
    }

    public async Task<IReadOnlyList<RegisterDocumentLine>> CalculateAsync(
        DateOnly periodMonth,
        CancellationToken cancellationToken = default)
    {
        _ = await _actualServiceQuantityClient.GetMonthTotalsAsync(
            periodMonth.Year,
            periodMonth.Month,
            cancellationToken);
        // TODO: implement the approved service cost calculation methodology.
        return [];
    }
}
