namespace Economist.DataAccess.Entities;

public class IncomeExpensesItem
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsFolder { get; set; }

    public IncomeExpensesTypes? TypeId { get; set; }

    public int? ParentId { get; set; }

    public IncomeExpensesItem? Parent { get; set; }

    public ICollection<IncomeExpensesItem> Children { get; set; } = new List<IncomeExpensesItem>();

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
