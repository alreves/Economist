namespace Economist.DataAccess.Entities;

public class ConditionallyFixedExpenseDocument
{
    public int Id { get; set; }

    public DateOnly OperationDate { get; set; }

    public int ArticleId { get; set; }

    public IncomeExpensesItem Article { get; set; } = null!;

    public int CharacteristicId { get; set; }

    public SubdivisionCharacteristic Characteristic { get; set; } = null!;

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<ConditionallyFixedExpenseAllocation> Allocations { get; set; } =
        new List<ConditionallyFixedExpenseAllocation>();
}
