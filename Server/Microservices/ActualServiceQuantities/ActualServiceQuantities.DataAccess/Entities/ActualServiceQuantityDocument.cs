namespace ActualServiceQuantities.DataAccess.Entities;

public class ActualServiceQuantityDocument
{
    public ulong Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public ProvidedService ProvidedService { get; set; } = null!;

    public string ProvidedServiceName { get; set; } = string.Empty;

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<ActualServiceQuantityLine> Lines { get; set; } =
        new List<ActualServiceQuantityLine>();
}
