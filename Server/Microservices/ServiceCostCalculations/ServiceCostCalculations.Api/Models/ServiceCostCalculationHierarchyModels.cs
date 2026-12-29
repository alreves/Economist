namespace ServiceCostCalculations.Api.Models;

public sealed class ServiceCostCalculationHierarchyDto
{
    public IReadOnlyList<HierarchyNodeDto> Nodes { get; set; } = [];

    public IReadOnlyList<HierarchyEdgeDto> Edges { get; set; } = [];
}

public sealed class HierarchyNodeDto
{
    public int SubdivisionId { get; set; }

    public string SubdivisionName { get; set; } = string.Empty;

    public int Level { get; set; }
}

public sealed class HierarchyEdgeDto
{
    public int ParentSubdivisionId { get; set; }

    public int ChildSubdivisionId { get; set; }
}
