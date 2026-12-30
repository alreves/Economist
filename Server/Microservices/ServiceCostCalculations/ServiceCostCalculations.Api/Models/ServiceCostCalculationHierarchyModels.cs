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

    public decimal IncomeTotal { get; set; }

    public decimal ExpenseTotal { get; set; }

    public decimal OwnExpenseTotal { get; set; }

    public decimal IndirectExpenseTotal { get; set; }

    public IReadOnlyList<HierarchyArticleTotalDto> IncomeArticles { get; set; } = [];

    public IReadOnlyList<HierarchyArticleTotalDto> ExpenseArticles { get; set; } = [];

    public HierarchyIndirectCalculationDto IndirectCalculation { get; set; } = new();
}

public sealed class HierarchyEdgeDto
{
    public int ParentSubdivisionId { get; set; }

    public int ChildSubdivisionId { get; set; }

    public decimal TransferAmount { get; set; }
}

public sealed class HierarchyArticleTotalDto
{
    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public decimal OwnAmount { get; set; }

    public decimal IndirectAmount { get; set; }
}

public sealed class HierarchyIndirectCalculationDto
{
    public decimal IncomeTotal { get; set; }

    public decimal OwnExpenseTotal { get; set; }

    public decimal IncomingIndirectTotal { get; set; }

    public decimal AvailableExpenseTotal { get; set; }

    public decimal UncoveredAmount { get; set; }

    public decimal ReversalAmount { get; set; }

    public decimal FinancialResult { get; set; }

    public IReadOnlyList<HierarchyIndirectTransferDto> IncomingTransfers { get; set; } = [];

    public IReadOnlyList<HierarchyIndirectTransferDto> OutgoingTransfers { get; set; } = [];
}

public sealed class HierarchyIndirectTransferDto
{
    public int RelatedSubdivisionId { get; set; }

    public string RelatedSubdivisionName { get; set; } = string.Empty;

    public int ArticleId { get; set; }

    public string ArticleName { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}
