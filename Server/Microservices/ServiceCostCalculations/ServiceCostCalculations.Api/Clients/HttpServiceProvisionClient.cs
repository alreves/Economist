using System.Net.Http.Json;

namespace ServiceCostCalculations.Api.Clients;

public sealed class HttpServiceProvisionClient : IServiceProvisionClient
{
    private readonly HttpClient _httpClient;

    public HttpServiceProvisionClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ServiceProvisionMonthMethod>> GetMonthMethodsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<MonthMethodContract>>(
            $"api/internal/service-provision/month-methods?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new ServiceProvisionMonthMethod(
                item.ExecutorSubdivisionId,
                item.DistributionMethodId))
            .ToList();
    }

    private sealed class MonthMethodContract
    {
        public int ExecutorSubdivisionId { get; set; }

        public int DistributionMethodId { get; set; }
    }
}
