namespace ServiceCostCalculations.DataAccess.Entities;

public class ServiceCostCalculationDocument
{
    public ulong Id { get; set; }

    public DateOnly PeriodMonth { get; set; }

    public string DocumentNumber { get; set; } = string.Empty;

    public int DocumentNumberYear { get; set; }

    public ServiceCostCalculationStatus Status { get; set; } =
        ServiceCostCalculationStatus.New;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public ICollection<ServiceCostCalculationLine> Lines { get; set; } =
        new List<ServiceCostCalculationLine>();
}
