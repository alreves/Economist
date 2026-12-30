using System.Net.Http.Json;

namespace ServiceCostCalculations.Api.Clients;

public sealed class HttpRegisterLedgerClient : IRegisterLedgerClient
{
    private readonly HttpClient _httpClient;

    public HttpRegisterLedgerClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<RegisterLedgerEntry>> GetMonthEntriesAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<RegisterEntryContract>>(
            $"api/internal/register/month?year={year}&month={month}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new RegisterLedgerEntry(
                item.SourceDocumentType,
                ulong.TryParse(item.SourceDocumentId, out var documentId) ? documentId : 0,
                item.SubdivisionId,
                item.SubdivisionName,
                item.ArticleId,
                item.ArticleName,
                item.TypeId,
                item.IncomeExpenseKindId,
                item.Amount,
                item.SourceSubdivisionId,
                item.SourceSubdivisionName))
            .ToList();
    }

    private sealed class RegisterEntryContract
    {
        public string SourceDocumentType { get; set; } = string.Empty;
        public string SourceDocumentId { get; set; } = "0";
        public int SubdivisionId { get; set; }
        public string SubdivisionName { get; set; } = string.Empty;
        public int ArticleId { get; set; }
        public string ArticleName { get; set; } = string.Empty;
        public int TypeId { get; set; }
        public int IncomeExpenseKindId { get; set; }
        public decimal Amount { get; set; }
        public int SourceSubdivisionId { get; set; }
        public string? SourceSubdivisionName { get; set; }
    }
}
