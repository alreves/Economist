namespace Economist.Messaging;

public static class MessagingTopics
{
    public const string IncomeExpensesRegister = "economist.income-expenses-register.v1";
    public const string ServiceCostCalculationCommands =
        "economist.service-cost-calculations.commands.v1";
    public const string ServiceCostCalculationCancellations =
        "economist.service-cost-calculations.cancellations.v1";
    public const string ActualServiceQuantitiesRegister =
        "economist.actual-service-quantities-register.v1";
    public const string ExpenseDistributionRegister =
        "economist.expense-distribution-register.v1";
}

public enum IncomeExpenseKind
{
    Own = 1,
    Indirect = 2
}

public sealed record RegisterDocumentChangedEvent(
    Guid EventId,
    string DocumentType,
    ulong DocumentId,
    string DocumentNumber,
    long Version,
    bool Deleted,
    DateOnly OperationDate,
    IReadOnlyList<RegisterDocumentLine> Lines,
    DateTime OccurredAtUtc);

public sealed record RegisterDocumentLine(
    int SubdivisionId,
    string SubdivisionName,
    int ArticleId,
    string ArticleName,
    int TypeId,
    decimal Amount,
    int IncomeExpenseKindId = (int)IncomeExpenseKind.Own,
    int SourceSubdivisionId = 0,
    string? SourceSubdivisionName = null);
