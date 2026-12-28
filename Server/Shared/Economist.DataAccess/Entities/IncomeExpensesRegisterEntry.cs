using Economist.Documents;

namespace Economist.DataAccess.Entities;

public class IncomeExpensesRegisterEntry
{
    public int Id { get; set; }

    public DocumentType DocumentType { get; set; }

    public int? InputLineId { get; set; }

    public IncomeExpensesInputLine? InputLine { get; set; }

    public int? ConditionallyFixedExpenseAllocationId { get; set; }

    public ConditionallyFixedExpenseAllocation? ConditionallyFixedExpenseAllocation { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public IncomeExpensesItem Article { get; set; } = null!;

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
