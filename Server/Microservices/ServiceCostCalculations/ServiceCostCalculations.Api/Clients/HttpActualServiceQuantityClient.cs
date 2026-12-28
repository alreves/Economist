using System.Net.Http.Json;

namespace ServiceCostCalculations.Api.Clients;

public sealed class HttpActualServiceQuantityClient : IActualServiceQuantityClient
{
    private readonly HttpClient _httpClient;

    public HttpActualServiceQuantityClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ActualServiceQuantityTotal>> GetMonthTotalsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<ActualServiceQuantityContract>>(
            $"api/internal/actual-service-quantities/month-totals?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(x => new ActualServiceQuantityTotal(
                x.SourceSubdivisionId,
                x.SourceSubdivisionName,
                x.ProvidedServiceId,
                x.ProvidedServiceName,
                x.RecipientSubdivisionId,
                x.RecipientSubdivisionName,
                x.Quantity))
            .ToList();
    }

    private sealed class ActualServiceQuantityContract
    {
        public int SourceSubdivisionId { get; set; }
        public string SourceSubdivisionName { get; set; } = string.Empty;
        public int ProvidedServiceId { get; set; }
        public string ProvidedServiceName { get; set; } = string.Empty;
        public int RecipientSubdivisionId { get; set; }
        public string RecipientSubdivisionName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
    }
}
