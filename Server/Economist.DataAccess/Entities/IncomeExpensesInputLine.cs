namespace Economist.DataAccess.Entities;

public class IncomeExpensesInputLine
{
    public int Id { get; set; }

    public ulong InputId { get; set; }

    public IncomeExpensesInput Input { get; set; } = null!;

    public int ArticleId { get; set; }

    public IncomeExpensesItem Article { get; set; } = null!;

    public decimal Amount { get; set; }

    public IncomeExpensesRegisterEntry? RegisterEntry { get; set; }
}
