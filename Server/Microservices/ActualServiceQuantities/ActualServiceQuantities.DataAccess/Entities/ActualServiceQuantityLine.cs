namespace ActualServiceQuantities.DataAccess.Entities;

public class ActualServiceQuantityLine
{
    public int Id { get; set; }

    public ulong DocumentId { get; set; }

    public ActualServiceQuantityDocument Document { get; set; } = null!;

    public int SourceSubdivisionId { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}
