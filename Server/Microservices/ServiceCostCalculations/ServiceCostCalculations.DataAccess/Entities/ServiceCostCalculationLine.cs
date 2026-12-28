namespace ServiceCostCalculations.DataAccess.Entities;

public class ServiceCostCalculationLine
{
    public int Id { get; set; }

    public ulong DocumentId { get; set; }

    public ServiceCostCalculationDocument Document { get; set; } = null!;

    public int SourceSubdivisionId { get; set; }

    public string SourceSubdivisionName { get; set; } = string.Empty;

    public int ProvidedServiceId { get; set; }

    public string ProvidedServiceName { get; set; } = string.Empty;

    public int RecipientSubdivisionId { get; set; }

    public string RecipientSubdivisionName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}
