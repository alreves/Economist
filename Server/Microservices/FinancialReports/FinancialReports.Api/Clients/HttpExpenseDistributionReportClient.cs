using System.Net.Http.Json;

namespace FinancialReports.Api.Clients;

public sealed class HttpExpenseDistributionReportClient : IExpenseDistributionReportClient
{
    private readonly HttpClient _httpClient;

    public HttpExpenseDistributionReportClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ExpenseDistributionReportPair>> GetMonthPairsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<ExpenseDistributionContract>>(
            $"api/internal/expense-distribution-register/month?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new ExpenseDistributionReportPair(
                item.SourceSubdivisionId,
                item.SourceSubdivisionName ?? string.Empty,
                item.RecipientSubdivisionId,
                item.RecipientSubdivisionName ?? string.Empty,
                item.Level))
            .ToList();
    }

    private sealed class ExpenseDistributionContract
    {
        public int SourceSubdivisionId { get; set; }

        public string? SourceSubdivisionName { get; set; }

        public int RecipientSubdivisionId { get; set; }

        public string? RecipientSubdivisionName { get; set; }

        public int? Level { get; set; }
    }
}
