namespace Economist.Articles;

public sealed record ArticleInfo(int Id, string Name, bool IsFolder, int? TypeId);

public interface IArticlesDirectoryClient
{
    Task<IReadOnlyList<ArticleInfo>> GetAllAsync(
        CancellationToken cancellationToken = default);

    async Task<ArticleInfo?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        (await GetAllAsync(cancellationToken)).FirstOrDefault(x => x.Id == id);
}
