namespace FixedExpenses.Api.Articles;

public sealed record ArticleInfo(
    int Id,
    string Name,
    bool IsFolder,
    int? TypeId);

public interface IIncomeExpensesArticleClient
{
    Task<IReadOnlyList<ArticleInfo>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<ArticleInfo?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);
}
