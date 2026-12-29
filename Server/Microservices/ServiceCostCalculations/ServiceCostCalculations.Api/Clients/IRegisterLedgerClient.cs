namespace ServiceCostCalculations.Api.Clients;

public sealed record RegisterLedgerEntry(
    string SourceDocumentType,
    ulong SourceDocumentId,
    int SubdivisionId,
    string SubdivisionName,
    int ArticleId,
    string ArticleName,
    int TypeId,
    int IncomeExpenseKindId,
    decimal Amount);

public interface IRegisterLedgerClient
{
    Task<IReadOnlyList<RegisterLedgerEntry>> GetMonthEntriesAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
