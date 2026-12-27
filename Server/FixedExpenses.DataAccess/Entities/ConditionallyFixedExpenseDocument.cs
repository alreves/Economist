namespace FixedExpenses.DataAccess.Entities;

public class ConditionallyFixedExpenseDocument
{
    public ulong Id { get; set; }

    public DateOnly OperationDate { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public int CharacteristicId { get; set; }

    public string CharacteristicName { get; set; } = string.Empty;

    public string? CharacteristicUnit { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<ConditionallyFixedExpenseAllocation> Allocations { get; set; } =
        new List<ConditionallyFixedExpenseAllocation>();
}
