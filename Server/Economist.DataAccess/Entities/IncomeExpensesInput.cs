namespace Economist.DataAccess.Entities;

public class IncomeExpensesInput
{
    public int Id { get; set; }

    public int SubdivisionId { get; set; }

    public Subdivision Subdivision { get; set; } = null!;

    public IncomeExpensesTypes TypeId { get; set; }

    public DateOnly OperationDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<IncomeExpensesInputLine> Lines { get; set; } = new List<IncomeExpensesInputLine>();
}
