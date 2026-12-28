using System.Net.Http.Json;

namespace IncomeExpenses.Api.Clients;

public sealed class HttpIncomeExpensesItemClient : IIncomeExpensesItemClient
{
    private readonly HttpClient _httpClient;

    public HttpIncomeExpensesItemClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<ArticleInfo>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var articles = await _httpClient.GetFromJsonAsync<List<ArticleContract>>(
            "api/income-expenses-items",
            cancellationToken);
        return (articles ?? [])
            .Select(x => new ArticleInfo(x.Id, x.Name, x.IsFolder, x.TypeId))
            .ToList();
    }

    private sealed class ArticleContract
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsFolder { get; set; }
        public int? TypeId { get; set; }
    }
}
