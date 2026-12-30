using System.Net.Http.Json;

namespace FinancialReports.Api.Clients;

public sealed class HttpActualServiceReportClient : IActualServiceReportClient
{
    private readonly HttpClient _httpClient;

    public HttpActualServiceReportClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ActualServiceReportTotal>> GetMonthTotalsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<ActualServiceContract>>(
            $"api/internal/actual-service-quantities/month-totals?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new ActualServiceReportTotal(
                item.SourceSubdivisionId,
                item.SourceSubdivisionName ?? string.Empty,
                item.ProvidedServiceId,
                item.ProvidedServiceName ?? string.Empty,
                item.RecipientSubdivisionId,
                item.RecipientSubdivisionName ?? string.Empty,
                item.Quantity))
            .ToList();
    }

    private sealed class ActualServiceContract
    {
        public int SourceSubdivisionId { get; set; }

        public string? SourceSubdivisionName { get; set; }

        public int ProvidedServiceId { get; set; }

        public string? ProvidedServiceName { get; set; }

        public int RecipientSubdivisionId { get; set; }

        public string? RecipientSubdivisionName { get; set; }

        public decimal Quantity { get; set; }
    }
}
