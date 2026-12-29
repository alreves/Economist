namespace ServiceCostCalculations.Api.Clients;

public sealed record ServiceProvisionMonthMethod(
    int ExecutorSubdivisionId,
    int DistributionMethodId);

public interface IServiceProvisionClient
{
    Task<IReadOnlyList<ServiceProvisionMonthMethod>> GetMonthMethodsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
