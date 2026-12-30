using System.Net.Http.Json;

namespace FinancialReports.Api.Clients;

public sealed class HttpServiceProvisionReportClient : IServiceProvisionReportClient
{
    private readonly HttpClient _httpClient;

    public HttpServiceProvisionReportClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ServiceProvisionReportMethod>> GetMonthMethodsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<ServiceProvisionContract>>(
            $"api/internal/service-provision/month-methods?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new ServiceProvisionReportMethod(
                item.ExecutorSubdivisionId,
                item.DistributionMethodId))
            .ToList();
    }

    private sealed class ServiceProvisionContract
    {
        public int ExecutorSubdivisionId { get; set; }

        public int DistributionMethodId { get; set; }
    }
}
