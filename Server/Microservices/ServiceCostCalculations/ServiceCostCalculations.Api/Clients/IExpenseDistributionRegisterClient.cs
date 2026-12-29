namespace ServiceCostCalculations.Api.Clients;

public sealed record ExpenseDistributionPair(
    int SourceSubdivisionId,
    string SourceSubdivisionName,
    int RecipientSubdivisionId,
    string RecipientSubdivisionName);

public interface IExpenseDistributionRegisterClient
{
    Task<IReadOnlyList<ExpenseDistributionPair>> GetMonthPairsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
