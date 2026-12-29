namespace ServiceCostCalculations.DataAccess.Entities;

public class ExpenseDistributionHierarchyRegisterEntry
{
    public int Id { get; set; }

    public ulong ServiceCostCalculationDocumentId { get; set; }

    public ServiceCostCalculationDocument ServiceCostCalculationDocument { get; set; } = null!;

    public DateOnly PeriodMonth { get; set; }

    public int? ParentSubdivisionId { get; set; }

    public string? ParentSubdivisionName { get; set; }

    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int Level { get; set; }
}
