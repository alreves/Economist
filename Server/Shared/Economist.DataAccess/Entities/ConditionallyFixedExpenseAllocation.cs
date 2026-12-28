namespace Economist.DataAccess.Entities;

public class ConditionallyFixedExpenseAllocation
{
    public int Id { get; set; }

    public ulong DocumentId { get; set; }

    public ConditionallyFixedExpenseDocument Document { get; set; } = null!;

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public decimal CharacteristicValue { get; set; }

    public decimal Amount { get; set; }

    public IncomeExpensesRegisterEntry? RegisterEntry { get; set; }
}
