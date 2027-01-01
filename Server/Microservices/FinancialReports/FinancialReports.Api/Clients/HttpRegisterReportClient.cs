using System.Net.Http.Json;
using System.Globalization;

namespace FinancialReports.Api.Clients;

public sealed class HttpRegisterReportClient : IRegisterReportClient
{
    private readonly HttpClient _httpClient;

    public HttpRegisterReportClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DateOnly?> GetLatestPeriodAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/internal/register/latest",
            cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LatestPeriodContract>(
            cancellationToken);
        return payload is null
            ? null
            : new DateOnly(payload.Year, payload.Month, 1);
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

    public async Task<IReadOnlyList<RegisterReportEntry>> GetPeriodEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var fromValue = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var toValue = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var items = await _httpClient.GetFromJsonAsync<List<RegisterEntryContract>>(
            $"api/internal/register/range?from={fromValue}&to={toValue}",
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

    private sealed class LatestPeriodContract
    {
        public int Year { get; set; }

        public int Month { get; set; }
    }
}
