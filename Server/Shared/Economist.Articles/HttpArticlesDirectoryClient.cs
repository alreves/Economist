using System.Net;
using System.Net.Http.Json;

namespace Economist.Articles;

public sealed class HttpArticlesDirectoryClient : IArticlesDirectoryClient
{
    private readonly HttpClient _httpClient;

    public HttpArticlesDirectoryClient(HttpClient httpClient)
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

    public async Task<ArticleInfo?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/income-expenses-items/{id}",
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var article = await response.Content.ReadFromJsonAsync<ArticleContract>(
            cancellationToken);
        return article is null
            ? null
            : new ArticleInfo(article.Id, article.Name, article.IsFolder, article.TypeId);
    }

    private sealed class ArticleContract
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsFolder { get; set; }

        public int? TypeId { get; set; }
    }
}
