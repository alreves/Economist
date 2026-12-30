using System.Net.Http.Json;

namespace FinancialReports.Api.Clients;

public sealed class HttpRegisterReportClient : IRegisterReportClient
{
    private readonly HttpClient _httpClient;

    public HttpRegisterReportClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<RegisterReportEntry>> GetYearEntriesAsync(
        int year,
        CancellationToken cancellationToken = default)
    {
        var items = await _httpClient.GetFromJsonAsync<List<RegisterEntryContract>>(
            $"api/internal/register/year?year={year}",
            cancellationToken);
        return (items ?? [])
            .Select(item => new RegisterReportEntry(
                item.SourceDocumentType,
                item.SourceDocumentNumber ?? string.Empty,
                item.SubdivisionId,
                item.SubdivisionName ?? string.Empty,
                item.SourceSubdivisionId,
                item.SourceSubdivisionName,
                item.ArticleId,
                item.ArticleName ?? string.Empty,
                item.TypeId,
                item.IncomeExpenseKindId,
                item.Amount,
                item.OperationDate))
            .ToList();
    }

    private sealed class RegisterEntryContract
    {
        public string SourceDocumentType { get; set; } = string.Empty;

        public string? SourceDocumentNumber { get; set; }

        public int SubdivisionId { get; set; }

        public string? SubdivisionName { get; set; }

        public int SourceSubdivisionId { get; set; }

        public string? SourceSubdivisionName { get; set; }

        public int ArticleId { get; set; }

        public string? ArticleName { get; set; }

        public int TypeId { get; set; }

        public int IncomeExpenseKindId { get; set; }

        public decimal Amount { get; set; }

        public DateOnly OperationDate { get; set; }
    }
}
