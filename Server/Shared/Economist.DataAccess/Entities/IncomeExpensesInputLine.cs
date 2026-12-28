namespace Economist.DataAccess.Entities;

public class IncomeExpensesInputLine
{
    public int Id { get; set; }

    public ulong InputId { get; set; }

    public IncomeExpensesInput Input { get; set; } = null!;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public IncomeExpensesRegisterEntry? RegisterEntry { get; set; }
}
