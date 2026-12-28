namespace IncomeExpenses.Api.Clients;

public sealed record ArticleInfo(int Id, string Name, bool IsFolder, int? TypeId);

public interface IIncomeExpensesItemClient
{
    Task<IReadOnlyList<ArticleInfo>> GetAllAsync(
        CancellationToken cancellationToken = default);
}
