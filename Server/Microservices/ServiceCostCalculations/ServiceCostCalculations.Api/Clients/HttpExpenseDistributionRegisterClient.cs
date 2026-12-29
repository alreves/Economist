using System.Net.Http.Json;

namespace ServiceCostCalculations.Api.Clients;

public sealed class HttpExpenseDistributionRegisterClient
    : IExpenseDistributionRegisterClient
{
    private readonly HttpClient _httpClient;

    public HttpExpenseDistributionRegisterClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ExpenseDistributionPair>> GetMonthPairsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<PairContract>>(
            $"api/internal/expense-distribution-register/month?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new ExpenseDistributionPair(
                item.SourceSubdivisionId,
                item.SourceSubdivisionName,
                item.RecipientSubdivisionId,
                item.RecipientSubdivisionName,
                item.Level))
            .ToList();
    }

    private sealed class PairContract
    {
        public int SourceSubdivisionId { get; set; }
        public string SourceSubdivisionName { get; set; } = string.Empty;
        public int RecipientSubdivisionId { get; set; }
        public string RecipientSubdivisionName { get; set; } = string.Empty;
        public int? Level { get; set; }
    }
}
